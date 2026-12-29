using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace App.E2ETests;

[Collection(E2ECollection.Name)]
public class KeyboardTests
{
    private readonly E2EFixture _fixture;

    public KeyboardTests(E2EFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task AC09_tab_enter_opens_picker()
    {
        await using var session = await PageSession.StartAsync(_fixture);
        await session.RunAsync(async page =>
        {
            await session.GotoStartAsync();
            await page.Keyboard.PressAsync("Tab");
            Assert.Equal("file-input", await page.EvaluateAsync<string>("document.activeElement.id"));
            var label = page.GetByText("browse", new PageGetByTextOptions { Exact = true });
            await Expect(label).ToHaveCSSAsync("outline-width", "3px");
            await Expect(label).ToHaveCSSAsync("outline-style", "solid");
            await Expect(label).ToHaveCSSAsync("outline-color", "rgb(11, 79, 156)");
            await PickWithKeyAsync(page, "Enter");
            await ResultExpect.SampleAsync(page);
        });
    }

    [Fact]
    public async Task AC09_space_opens_picker()
    {
        await using var session = await PageSession.StartAsync(_fixture);
        await session.RunAsync(async page =>
        {
            await session.GotoStartAsync();
            await page.Keyboard.PressAsync("Tab");
            await PickWithKeyAsync(page, "Space");
            await ResultExpect.SampleAsync(page);
        });
    }

    private static async Task PickWithKeyAsync(IPage page, string key)
    {
        var chooser = await page.RunAndWaitForFileChooserAsync(() => page.Keyboard.PressAsync(key));
        await chooser.SetFilesAsync(TestFiles.Sample);
    }
}
