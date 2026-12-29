using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace App.E2ETests;

[Collection(E2ECollection.Name)]
public class ResultFlowTests
{
    private readonly E2EFixture _fixture;

    public ResultFlowTests(E2EFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task AC03_sample_through_browse()
    {
        await using var session = await PageSession.StartAsync(_fixture);
        await session.RunAsync(async page =>
        {
            await session.GotoStartAsync();
            await session.ChooseFileAsync(TestFiles.Sample);
            await ResultExpect.SampleAsync(page);
        });
    }

    [Fact]
    public async Task AC06_three_valid_file()
    {
        using var files = new TestFiles();
        await using var session = await PageSession.StartAsync(_fixture);
        await session.RunAsync(async page =>
        {
            await session.GotoStartAsync();
            await session.ChooseFileAsync(files.ThreeValid());
            await ResultExpect.ValidAsync(page, 3);
        });
    }

    [Fact]
    public async Task AC06_upper_case_extension()
    {
        using var files = new TestFiles();
        await using var session = await PageSession.StartAsync(_fixture);
        await session.RunAsync(async page =>
        {
            await session.GotoStartAsync();
            await session.ChooseFileAsync(files.ThreeValid("UPPER.CSV"));
            await ResultExpect.ValidAsync(page, 3);
        });
    }

    [Fact]
    public async Task AC07_valid_replaces_sample()
    {
        using var files = new TestFiles();
        await using var session = await PageSession.StartAsync(_fixture);
        await session.RunAsync(async page =>
        {
            await session.GotoStartAsync();
            await session.ChooseFileAsync(TestFiles.Sample);
            await ResultExpect.SampleAsync(page);
            await session.ChooseFileAsync(files.ThreeValid());
            await ResultExpect.ValidAsync(page, 3);
            await Expect(page.Locator("#result table")).ToHaveCountAsync(0);
            await Expect(page.Locator("#result .tile-value").Filter(
                new LocatorFilterOptions { HasTextRegex = new System.Text.RegularExpressions.Regex("^14$") })).ToHaveCountAsync(0);
        });
    }

    [Fact]
    public async Task AC07_text_file_replaces_valid()
    {
        using var files = new TestFiles();
        await using var session = await PageSession.StartAsync(_fixture);
        await session.RunAsync(async page =>
        {
            await session.GotoStartAsync();
            await session.ChooseFileAsync(files.ThreeValid());
            await ResultExpect.ValidAsync(page, 3);
            await session.ChooseFileAsync(files.Text("notes.txt", "just notes\n"));
            var result = page.Locator("#result");
            await Expect(result.Locator(".message-error")).ToHaveCountAsync(1);
            await Expect(result.Locator(".message-error")).ToHaveTextAsync("Only .csv files can be checked.");
            await Expect(result.Locator(".tile, .rule-chip, table, .banner-success")).ToHaveCountAsync(0);
        });
    }

    [Fact]
    public async Task AC07_same_sample_twice()
    {
        await using var session = await PageSession.StartAsync(_fixture);
        await session.RunAsync(async page =>
        {
            await session.GotoStartAsync();
            await session.ChooseFileAsync(TestFiles.Sample);
            await ResultExpect.SampleAsync(page);
            await session.ChooseFileAsync(TestFiles.Sample);
            await ResultExpect.SampleAsync(page);
        });
    }
}
