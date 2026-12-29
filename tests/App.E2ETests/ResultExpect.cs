using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace App.E2ETests;

/// <summary>Shared checks of the result region (#result).</summary>
public static class ResultExpect
{
    private static readonly string[] Rules =
        { "Required field", "Duplicate invoice number", "Date format", "Numeric value", "Totals check" };

    private static readonly string[][] SampleRows =
    {
        new[] { "5", "INV-1004", "Date format", "Date '2024-02-30' is not a valid date in YYYY-MM-DD format." },
        new[] { "7", "INV-1006", "Required field", "Required field 'vendor' is empty." },
        new[] { "8", "INV-1007", "Date format", "Date '15/02/2024' is not a valid date in YYYY-MM-DD format." },
        new[] { "9", "INV-1008", "Numeric value", "Value 'abc' in column 'net' is not a valid number." },
        new[] { "11", "INV-1010", "Duplicate invoice number", "Invoice number 'INV-1010' also appears in row 12." },
        new[] { "12", "INV-1010", "Duplicate invoice number", "Invoice number 'INV-1010' also appears in row 11." },
        new[] { "13", "INV-1011", "Totals check", "net + vat = 1452.00 but total is 1500.00 (difference 48.00, allowed 0.01)." },
        new[] { "14", "INV-1012", "Required field", "Required field 'vendor' is empty." },
        new[] { "14", "INV-1012", "Required field", "Required field 'total' is empty." },
        new[] { "14", "INV-1012", "Date format", "Date '2024-13-01' is not a valid date in YYYY-MM-DD format." },
    };

    public static async Task SampleAsync(IPage page)
    {
        await TilesAsync(page, "14", "6", "8");
        await ChipsAsync(page, "3", "2", "3", "1", "1");

        var result = page.Locator("#result");
        await Expect(result.Locator("table")).ToHaveCountAsync(1);
        await Expect(result.Locator("th")).ToHaveTextAsync(new[] { "Row", "Invoice number", "Rule", "Message" });
        var rows = result.Locator("tbody tr");
        await Expect(rows).ToHaveCountAsync(SampleRows.Length);
        for (var i = 0; i < SampleRows.Length; i++)
        {
            var cells = rows.Nth(i).Locator("td");
            await Expect(cells).ToHaveTextAsync(SampleRows[i]);
            await Expect(cells.Nth(2).Locator(".rule-badge")).ToHaveTextAsync(SampleRows[i][2]);
        }
    }

    public static async Task ValidAsync(IPage page, int n)
    {
        await TilesAsync(page, n.ToString(), n.ToString(), "0");
        await ChipsAsync(page, "0", "0", "0", "0", "0");
        var result = page.Locator("#result");
        await Expect(result.Locator(".banner-success")).ToHaveCountAsync(1);
        await Expect(result.Locator(".banner-success")).ToHaveTextAsync($"All {n} rows are valid.");
        await Expect(result.Locator("table")).ToHaveCountAsync(0);
    }

    private static async Task TilesAsync(IPage page, string total, string valid, string errors)
    {
        var tiles = page.Locator("#result .tile");
        await Expect(tiles).ToHaveCountAsync(3);
        await Expect(tiles.Locator(".tile-label")).ToHaveTextAsync(new[] { "Total rows", "Valid rows", "Rows with errors" });
        await Expect(tiles.Locator(".tile-value")).ToHaveTextAsync(new[] { total, valid, errors });
    }

    private static async Task ChipsAsync(IPage page, params string[] counts)
    {
        var chips = page.Locator("#result .rule-chip");
        await Expect(chips).ToHaveCountAsync(Rules.Length);
        await Expect(chips.Locator(".rule-chip-name")).ToHaveTextAsync(Rules);
        await Expect(chips.Locator(".rule-chip-count")).ToHaveTextAsync(counts);
    }
}
