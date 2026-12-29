using static Microsoft.Playwright.Assertions;

namespace App.E2ETests;

[Collection(E2ECollection.Name)]
public class CraftedCsvTests
{
    private readonly E2EFixture _fixture;

    public CraftedCsvTests(E2EFixture fixture) => _fixture = fixture;

    // RunAsync fails the test on a dialog or a page error, so the dialog flag stays false (THR-03).
    [Fact]
    public async Task AC11_crafted_vendor_stays_text()
    {
        using var files = new TestFiles();
        var path = files.Text("crafted.csv",
            "invoice_number,vendor,date,net,vat,total\n" +
            "INV-1,<img src=x onerror=alert(1)>,,100.00,21.00,121.00\n");
        await using var session = await PageSession.StartAsync(_fixture);
        await session.RunAsync(async page =>
        {
            await session.GotoStartAsync();
            await session.ChooseFileAsync(path);
            var result = page.Locator("#result");
            await Expect(result.Locator("tbody tr")).ToHaveCountAsync(1);
            await Expect(result.Locator("tbody tr td")).ToHaveTextAsync(
                new[] { "2", "INV-1", "Required field", "Required field 'date' is empty." });
            await Expect(result.Locator("img")).ToHaveCountAsync(0);
        });
    }
}
