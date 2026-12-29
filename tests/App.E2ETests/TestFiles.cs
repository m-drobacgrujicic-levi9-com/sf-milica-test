using System.Text;
using App.Tests;

namespace App.E2ETests;

/// <summary>One temp folder per test, deleted on Dispose. All values are made up (A-09).</summary>
public sealed class TestFiles : IDisposable
{
    private const string Header = "invoice_number,vendor,date,net,vat,total\n";

    private readonly string _folder = Directory.CreateTempSubdirectory("e2e-files").FullName;

    public static string Sample => RepoPaths.File("samples", "sample-invoices.csv");

    public string Text(string name, string content)
    {
        var path = Path.Combine(_folder, name);
        File.WriteAllText(path, content, new UTF8Encoding(false));
        return path;
    }

    public string Bytes(string name, byte[] content)
    {
        var path = Path.Combine(_folder, name);
        File.WriteAllBytes(path, content);
        return path;
    }

    public string ThreeValid(string name = "valid.csv") => Text(name, Header +
        "INV-1,Vendor A,2024-01-15,100.00,21.00,121.00\n" +
        "INV-2,Vendor B,2024-01-15,100.00,21.00,121.00\n" +
        "INV-3,Vendor C,2024-01-15,100.00,21.00,121.00\n");

    public string TotalsBreaking(int rows, string name = "totals.csv") => Text(name, TotalsBreakingContent(rows));

    /// <summary>A file of Totals-breaking rows whose size in bytes lies in [minBytes, maxBytes].</summary>
    public string TotalsBreakingOfSize(long minBytes, long maxBytes, string name = "big.csv")
    {
        var content = new StringBuilder(Header);
        for (var i = 1; content.Length < minBytes; i++) content.Append(BreakingRow(i));
        if (content.Length > maxBytes)
            throw new InvalidOperationException($"size {content.Length} is above {maxBytes}");
        return Text(name, content.ToString());
    }

    private static string TotalsBreakingContent(int rows)
    {
        var content = new StringBuilder(Header);
        for (var i = 1; i <= rows; i++) content.Append(BreakingRow(i));
        return content.ToString();
    }

    private static string BreakingRow(int i) => $"INV-{i},Vendor A,2024-01-15,100.00,21.00,999.00\n";

    public void Dispose() => Directory.Delete(_folder, recursive: true);
}
