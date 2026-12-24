using System.Diagnostics;
using System.Text;

namespace App.Tests;

// Run with: dotnet test tests/App.PerfTests --nologo (not part of App.sln).
public class ValidatorPerfTests
{
    private static string BuildCsv(int rows)
    {
        var sb = new StringBuilder("invoice_number,vendor,date,net,vat,total\n");
        for (var i = 1; i <= rows; i++)
        {
            var month = i % 12 + 1;
            var day = i % 28 + 1;
            sb.Append($"INV-{i:D6},Vendor {i % 100} Ltd,2024-{month:D2}-{day:D2},100.00,21.00,121.00\n");
        }
        return sb.ToString();
    }

    private static double TimeMs(string csv)
    {
        var watch = Stopwatch.StartNew();
        var result = JsValidator.ValidateCsv(csv);
        watch.Stop();
        Assert.Equal("checked", result.Status);
        Assert.Empty(result.Errors);
        return watch.Elapsed.TotalMilliseconds;
    }

    [Fact]
    public void NFR01_10000_valid_rows_are_checked_in_under_2_seconds()
    {
        var csv = BuildCsv(10_000);
        Assert.InRange(csv.Length, 500_000, 700_000);
        JsValidator.ValidateCsv(csv); // warm up

        var watch = Stopwatch.StartNew();
        var result = JsValidator.ValidateCsv(csv);
        watch.Stop();

        Console.WriteLine($"NFR-01: 10000 rows, {csv.Length} bytes: {watch.ElapsedMilliseconds} ms");
        Assert.Equal("checked", result.Status);
        Assert.Equal(10_000, result.Summary!.TotalRows);
        Assert.Empty(result.Errors);
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(2), $"took {watch.ElapsedMilliseconds} ms");
    }

    [Fact]
    public void THR03_four_times_the_rows_take_less_than_8_times_as_long()
    {
        var small = BuildCsv(10_000);
        var large = BuildCsv(40_000);
        JsValidator.ValidateCsv(small); // warm up

        var smallMs = TimeMs(small);
        var largeMs = TimeMs(large);

        Console.WriteLine($"THR-03: 10000 rows {smallMs:F0} ms, 40000 rows {largeMs:F0} ms");
        Assert.True(largeMs < 8 * smallMs, $"10000 rows: {smallMs:F0} ms, 40000 rows: {largeMs:F0} ms");
    }
}
