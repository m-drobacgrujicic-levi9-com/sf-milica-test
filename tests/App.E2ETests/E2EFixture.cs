using App.Tests;
using Microsoft.Playwright;

[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace App.E2ETests;

[CollectionDefinition(Name)]
public sealed class E2ECollection : ICollectionFixture<E2EFixture>
{
    public const string Name = "e2e";
}

/// <summary>One Playwright, one headless Chromium and one page server for the whole run (AC-01).</summary>
public sealed class E2EFixture : IAsyncLifetime
{
    public const string InstallCommand = "pwsh tests/App.E2ETests/bin/Debug/net8.0/playwright.ps1 install chromium";

    private IPlaywright? _playwright;
    private PageServer? _server;

    public IBrowser Browser { get; private set; } = null!;
    public PageServer Server => _server!;

    public async Task InitializeAsync()
    {
        _server = new PageServer(RepoPaths.Root);
        _playwright = await Playwright.CreateAsync();
        Browser = await LaunchChromiumAsync(_playwright);
    }

    public static async Task<IBrowser> LaunchChromiumAsync(IPlaywright playwright)
    {
        try
        {
            return await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = true });
        }
        catch (PlaywrightException e) when (e.Message.Contains("Executable doesn't exist"))
        {
            throw new InvalidOperationException(
                "Chromium is not installed for Playwright. Install it once with: " + InstallCommand, e);
        }
    }

    public async Task DisposeAsync()
    {
        if (Browser != null) await Browser.CloseAsync();
        _playwright?.Dispose();
        if (_server != null) await _server.DisposeAsync();
    }
}
