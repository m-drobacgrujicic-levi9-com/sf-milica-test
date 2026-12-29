using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace App.E2ETests;

[Collection(E2ECollection.Name)]
public class LayoutTests
{
    private readonly E2EFixture _fixture;

    public LayoutTests(E2EFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task AC10_sticky_header()
    {
        using var files = new TestFiles();
        await using var session = await PageSession.StartAsync(_fixture,
            new SessionOptions { Viewport = new ViewportSize { Width = 1280, Height = 600 } });
        await session.RunAsync(async page =>
        {
            await session.GotoStartAsync();
            await session.ChooseFileAsync(files.TotalsBreaking(200));
            await Expect(page.Locator("#result tbody tr")).ToHaveCountAsync(200);

            await page.Locator(".table-wrap").EvaluateAsync("e => { e.scrollTop = e.scrollHeight; }");

            var offset = await page.EvaluateAsync<double>(
                "() => Math.abs(document.querySelector('thead tr').getBoundingClientRect().top" +
                " - document.querySelector('.table-wrap').getBoundingClientRect().top)");
            Assert.True(offset <= 1, $"header is {offset} px from the top of .table-wrap");
            Assert.Equal(0, await page.EvaluateAsync<double>("() => window.scrollY"));
        });
    }

    [Fact]
    public async Task AC10_no_horizontal_scroll_at_360()
    {
        await using var session = await PageSession.StartAsync(_fixture,
            new SessionOptions { Viewport = new ViewportSize { Width = 360, Height = 740 } });
        await session.RunAsync(async page =>
        {
            await session.GotoStartAsync();
            await session.ChooseFileAsync(TestFiles.Sample);
            await ResultExpect.SampleAsync(page);

            var widths = await page.EvaluateAsync<double[]>(
                "() => [document.documentElement.scrollWidth, document.documentElement.clientWidth]");
            Assert.True(widths[0] <= widths[1], $"scrollWidth {widths[0]} is above clientWidth {widths[1]}");

            var rights = await page.EvaluateAsync<double[]>(
                "() => [...document.querySelectorAll('.tile')].map(t => t.getBoundingClientRect().right)");
            Assert.Equal(3, rights.Length);
            Assert.All(rights, right => Assert.True(right <= 360, $"a tile ends at {right} px"));
        });
    }
}
