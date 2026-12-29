using Microsoft.Playwright;

namespace App.E2ETests;

[Collection(E2ECollection.Name)]
public class StartPageTests
{
    private readonly E2EFixture _fixture;

    public StartPageTests(E2EFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task AC02_start_state()
    {
        await using var session = await PageSession.StartAsync(_fixture);
        await session.RunAsync(async page =>
        {
            var responses = new System.Collections.Concurrent.ConcurrentQueue<(string Path, int Status)>();
            page.Response += (_, r) => responses.Enqueue((new Uri(r.Url).AbsolutePath, r.Status));

            await session.GotoStartAsync();

            await Assertions.Expect(page).ToHaveTitleAsync("Invoice CSV checker");
            await Assertions.Expect(page.Locator("h1")).ToHaveTextAsync("Invoice CSV checker");
            await Assertions.Expect(page.GetByText(
                "The file stays on this computer. It is checked in your browser and is never sent anywhere.",
                new PageGetByTextOptions { Exact = true })).ToBeVisibleAsync();
            var dropArea = page.Locator("#drop-area");
            await Assertions.Expect(dropArea).ToContainTextAsync("Drag your CSV here or");
            await Assertions.Expect(dropArea.GetByText("browse", new LocatorGetByTextOptions { Exact = true })).ToBeVisibleAsync();
            await Assertions.Expect(dropArea.GetByText(".csv files only, up to 10 MB", new LocatorGetByTextOptions { Exact = true })).ToBeVisibleAsync();
            await Assertions.Expect(page.Locator("#result")).ToBeEmptyAsync();
            await Assertions.Expect(page.Locator("#result")).ToHaveAttributeAsync("aria-live", "polite");
            Assert.Equal("", await page.Locator("#result").InnerTextAsync());

            var ok = responses.Where(r => r.Status == 200).Select(r => r.Path).OrderBy(p => p).ToArray();
            Assert.Equal(new[] { "/index.html", "/src/invoice-validator.js", "/src/page.css", "/src/page.js" }, ok);
            var others = responses.Where(r => r.Status != 200 && r.Path != "/favicon.ico").ToArray();
            Assert.Empty(others);
            Assert.All(responses.Where(r => r.Status == 200), r => Assert.Contains(r.Path, ok));
        });
    }
}
