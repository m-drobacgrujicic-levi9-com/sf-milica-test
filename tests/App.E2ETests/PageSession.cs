using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using App.Tests;
using Microsoft.Playwright;

namespace App.E2ETests;

public sealed class SessionOptions
{
    public ViewportSize? Viewport { get; init; }
    public ReducedMotion? ReducedMotion { get; init; }
    public IReadOnlyList<string> InitScripts { get; init; } = Array.Empty<string>();
}

/// <summary>
/// One browser context and page for one test, with the guards of A-10 and AC-13 and the failure evidence of AC-14.
/// </summary>
public sealed class PageSession : IAsyncDisposable
{
    private const float TimeoutMs = 10_000; // NFR-03

    private const string CspListener =
        "document.addEventListener('securitypolicyviolation', e => window.__reportCsp(" +
        "e.violatedDirective + ' blocked ' + e.blockedURI));";

    private readonly E2EFixture _fixture;
    private readonly IBrowserContext _context;
    private readonly ConcurrentQueue<string> _pageErrors = new();
    private readonly ConcurrentQueue<string> _outsideRequests = new();
    private volatile bool _dialogOpened;
    private volatile bool _fileUrlPage;

    public IPage Page { get; }

    private PageSession(E2EFixture fixture, IBrowserContext context, IPage page)
    {
        _fixture = fixture;
        _context = context;
        Page = page;
    }

    public static async Task<PageSession> StartAsync(E2EFixture fixture, SessionOptions? options = null)
    {
        options ??= new SessionOptions();
        Assertions.SetDefaultExpectTimeout(TimeoutMs);
        var context = await fixture.Browser.NewContextAsync(new BrowserNewContextOptions
        {
            ViewportSize = options.Viewport,
            ReducedMotion = options.ReducedMotion,
        });
        context.SetDefaultTimeout(TimeoutMs);
        context.SetDefaultNavigationTimeout(TimeoutMs);
        var page = await context.NewPageAsync();
        var session = new PageSession(fixture, context, page);
        await session.InstallGuardsAsync(options);
        await context.Tracing.StartAsync(new TracingStartOptions { Screenshots = true, Snapshots = true });
        return session;
    }

    private async Task InstallGuardsAsync(SessionOptions options)
    {
        Page.PageError += (_, message) => _pageErrors.Enqueue("page error: " + message);
        await Page.ExposeFunctionAsync<string, bool>("__reportCsp", detail =>
        {
            _pageErrors.Enqueue("page error: securitypolicyviolation: " + detail);
            return true;
        });
        await Page.AddInitScriptAsync(CspListener);
        foreach (var script in options.InitScripts) await Page.AddInitScriptAsync(script);

        Page.Request += (_, request) =>
        {
            if (!IsAllowed(request.Url)) _outsideRequests.Enqueue(request.Url);
        };
        Page.Dialog += (_, dialog) =>
        {
            _dialogOpened = true;
            _ = dialog.DismissAsync();
        };
    }

    private bool IsAllowed(string url)
    {
        if (_fileUrlPage) return IsRepoFileUrl(url);
        return url.StartsWith(_fixture.Server.BaseUrl, StringComparison.Ordinal);
    }

    private static bool IsRepoFileUrl(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || !uri.IsFile) return false;
        var root = Path.GetFullPath(RepoPaths.Root) + Path.DirectorySeparatorChar;
        return Path.GetFullPath(uri.LocalPath).StartsWith(root, StringComparison.Ordinal);
    }

    public Task GotoStartAsync() => Page.GotoAsync(_fixture.Server.BaseUrl + "index.html");

    public Task GotoFileUrlAsync()
    {
        _fileUrlPage = true;
        return Page.GotoAsync(new Uri(RepoPaths.File("index.html")).AbsoluteUri);
    }

    public async Task ChooseFileAsync(string path)
    {
        var chooser = await Page.RunAndWaitForFileChooserAsync(
            () => Page.GetByText("browse", new PageGetByTextOptions { Exact = true }).ClickAsync());
        await chooser.SetFilesAsync(path);
    }

    public static string EvidenceFolder(string name) => RepoPaths.File("tests", "App.E2ETests", "TestResults", "e2e", name);

    /// <summary>Runs the body, then fails on the first page error, outside request or dialog (A-10, AC-13).</summary>
    public async Task RunAsync(Func<IPage, Task> body, [CallerMemberName] string name = "")
    {
        var folder = EvidenceFolder(name);
        if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);

        Exception? bodyError = null;
        try { await body(Page); }
        catch (Exception e) { bodyError = e; }

        var guardMessage = GuardFailure();
        if (guardMessage == null && bodyError == null)
        {
            await _context.Tracing.StopAsync();
            return;
        }
        await SaveEvidenceAsync(folder);
        if (guardMessage != null) throw new InvalidOperationException(guardMessage, bodyError);
        ExceptionDispatchInfo.Capture(bodyError!).Throw();
    }

    private string? GuardFailure()
    {
        if (_pageErrors.TryPeek(out var error)) return error;
        if (_outsideRequests.TryPeek(out var url)) return "request outside the page server: " + url;
        return _dialogOpened ? "a dialog opened" : null;
    }

    private async Task SaveEvidenceAsync(string folder)
    {
        Directory.CreateDirectory(folder);
        await Page.ScreenshotAsync(new PageScreenshotOptions { Path = Path.Combine(folder, "screenshot.png") });
        await _context.Tracing.StopAsync(new TracingStopOptions { Path = Path.Combine(folder, "trace.zip") });
    }

    public async ValueTask DisposeAsync() => await _context.CloseAsync();
}
