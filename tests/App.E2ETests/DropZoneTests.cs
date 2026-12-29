using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace App.E2ETests;

[Collection(E2ECollection.Name)]
public class DropZoneTests
{
    private const string Area = "#drop-area";
    private readonly E2EFixture _fixture;

    public DropZoneTests(E2EFixture fixture) => _fixture = fixture;

    private static Task<IJSHandle> TransferAsync(IPage page, string? text) => page.EvaluateHandleAsync(
        @"text => {
            const transfer = new DataTransfer();
            if (text !== null) transfer.items.add(new File([text], 'sample-invoices.csv', { type: 'text/csv' }));
            return transfer;
        }", text);

    private static Task DispatchAsync(IPage page, string type, IJSHandle transfer) =>
        page.DispatchEventAsync(Area, type, new { dataTransfer = transfer });

    [Fact]
    public async Task AC04_drag_over_and_leave()
    {
        await using var session = await PageSession.StartAsync(_fixture);
        await session.RunAsync(async page =>
        {
            await session.GotoStartAsync();
            var transfer = await TransferAsync(page, await File.ReadAllTextAsync(TestFiles.Sample));
            var area = page.Locator(Area);
            await DispatchAsync(page, "dragenter", transfer);
            await DispatchAsync(page, "dragover", transfer);
            await Expect(area).ToHaveClassAsync("drop-area over");
            await Expect(area).ToHaveCSSAsync("background-color", "rgb(230, 240, 251)");
            await DispatchAsync(page, "dragleave", transfer);
            await Expect(area).ToHaveClassAsync("drop-area");
        });
    }

    [Fact]
    public async Task AC04_drop_sample()
    {
        await using var session = await PageSession.StartAsync(_fixture);
        await session.RunAsync(async page =>
        {
            await session.GotoStartAsync();
            var transfer = await TransferAsync(page, await File.ReadAllTextAsync(TestFiles.Sample));
            await DispatchAsync(page, "dragover", transfer);
            await DispatchAsync(page, "drop", transfer);
            await Expect(page.Locator(Area)).ToHaveClassAsync("drop-area");
            await ResultExpect.SampleAsync(page);
        });
    }

    [Fact]
    public async Task AC04_drop_empty_transfer()
    {
        await using var session = await PageSession.StartAsync(_fixture);
        await session.RunAsync(async page =>
        {
            await session.GotoStartAsync();
            var transfer = await TransferAsync(page, null);
            await DispatchAsync(page, "dragover", transfer);
            await DispatchAsync(page, "drop", transfer);
            await Expect(page.Locator(Area)).ToHaveClassAsync("drop-area");
            await Expect(page.Locator("#result")).ToBeEmptyAsync();
        });
    }
}
