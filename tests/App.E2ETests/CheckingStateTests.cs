using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace App.E2ETests;

[Collection(E2ECollection.Name)]
public class CheckingStateTests
{
    // Test-only held read (A-06): each readAsText waits until window.__releaseRead(fileName) is called, then runs the
    // original read. A release that comes before the read is remembered. window.__readsDone counts finished reads.
    private const string HeldRead = """
        (() => {
          const original = FileReader.prototype.readAsText;
          const released = new Set();
          const waiting = {};
          window.__readsDone = 0;
          window.__releaseRead = (name) => {
            released.add(name);
            (waiting[name] || []).splice(0).forEach((run) => run());
          };
          FileReader.prototype.readAsText = function (file, encoding) {
            this.addEventListener('loadend', () => { window.__readsDone += 1; });
            const run = () => original.call(this, file, encoding);
            if (released.has(file.name)) { run(); return; }
            (waiting[file.name] = waiting[file.name] || []).push(run);
          };
        })();
        """;

    private static readonly SessionOptions Held = new() { InitScripts = new[] { HeldRead } };

    private readonly E2EFixture _fixture;

    public CheckingStateTests(E2EFixture fixture) => _fixture = fixture;

    private static Task ReleaseAsync(IPage page, string fileName) =>
        page.EvaluateAsync("name => window.__releaseRead(name)", fileName);

    private static async Task ExpectSpinnerAsync(IPage page, string animationName)
    {
        var spinner = page.Locator("#result .spinner");
        await Expect(spinner).ToHaveCountAsync(1);
        await Expect(spinner).ToHaveAttributeAsync("aria-hidden", "true");
        await Expect(page.Locator("#result")).ToContainTextAsync("Checking file…");
        await Expect(spinner).ToHaveCSSAsync("animation-name", animationName);
    }

    [Fact]
    public async Task AC08_spinner_while_reading()
    {
        await using var session = await PageSession.StartAsync(_fixture, Held);
        await session.RunAsync(async page =>
        {
            await session.GotoStartAsync();
            await session.ChooseFileAsync(TestFiles.Sample);
            await ExpectSpinnerAsync(page, "spin");
            await ReleaseAsync(page, "sample-invoices.csv");
            await ResultExpect.SampleAsync(page);
        });
    }

    [Fact]
    public async Task AC08_reduced_motion_spinner_does_not_turn()
    {
        var options = new SessionOptions { InitScripts = Held.InitScripts, ReducedMotion = ReducedMotion.Reduce };
        await using var session = await PageSession.StartAsync(_fixture, options);
        await session.RunAsync(async page =>
        {
            await session.GotoStartAsync();
            await session.ChooseFileAsync(TestFiles.Sample);
            await ExpectSpinnerAsync(page, "none");
            await ReleaseAsync(page, "sample-invoices.csv");
            await ResultExpect.SampleAsync(page);
        });
    }

    [Fact]
    public async Task AC08_latest_file_wins()
    {
        using var files = new TestFiles();
        var second = files.ThreeValid("second.csv");
        await using var session = await PageSession.StartAsync(_fixture, Held);
        await session.RunAsync(async page =>
        {
            await session.GotoStartAsync();
            await session.ChooseFileAsync(TestFiles.Sample);
            await session.ChooseFileAsync(second);
            await ReleaseAsync(page, "second.csv");
            await ResultExpect.ValidAsync(page, 3);
            await ReleaseAsync(page, "sample-invoices.csv");
            await page.WaitForFunctionAsync("window.__readsDone === 2");
            await ResultExpect.ValidAsync(page, 3);
        });
    }
}
