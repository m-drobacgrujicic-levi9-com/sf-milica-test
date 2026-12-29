using System.Diagnostics;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace App.E2ETests;

[Collection(E2ECollection.Name)]
public class LargeFileTests
{
    private readonly E2EFixture _fixture;

    public LargeFileTests(E2EFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task NFR01_ten_mb_file_under_5_s()
    {
        using var files = new TestFiles();
        var path = files.TotalsBreakingOfSize(10_400_001, 10_485_760);
        await using var session = await PageSession.StartAsync(_fixture);
        await session.RunAsync(async page =>
        {
            await session.GotoStartAsync();
            var chooser = await page.RunAndWaitForFileChooserAsync(
                () => page.GetByText("browse", new PageGetByTextOptions { Exact = true }).ClickAsync());

            var watch = Stopwatch.StartNew();
            await chooser.SetFilesAsync(path);
            await Expect(page.Locator(".table-wrap")).ToBeVisibleAsync();
            watch.Stop();

            Assert.True(watch.Elapsed < TimeSpan.FromSeconds(5), $"the result took {watch.Elapsed.TotalSeconds:F2} s");
        });
    }
}
