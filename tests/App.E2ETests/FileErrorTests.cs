using System.Text;
using static Microsoft.Playwright.Assertions;

namespace App.E2ETests;

[Collection(E2ECollection.Name)]
public class FileErrorTests
{
    private const string Header = "invoice_number,vendor,date,net,vat,total\n";
    private const int TooBigBytes = 10_485_761;

    private readonly E2EFixture _fixture;

    public FileErrorTests(E2EFixture fixture) => _fixture = fixture;

    public static TheoryData<string, string> Rows => new()
    {
        { "notes.txt", "Only .csv files can be checked." },
        { "big.csv", "The file is larger than 10 MB and was not checked." },
        { "empty.csv", "The file is empty. Choose a CSV file with a header row and at least one invoice row." },
        { "header.csv", "The file has a header row but no invoice rows." },
        { "missing.csv", "Missing required column(s): vat. No rows were checked." },
        { "quote.csv", "The file could not be read: a quoted field that starts in row 2 is not closed." },
    };

    [Theory]
    [MemberData(nameof(Rows))]
    public async Task AC05_file_errors(string name, string message)
    {
        using var files = new TestFiles();
        var path = CreateFile(files, name);
        await using var session = await PageSession.StartAsync(_fixture);
        await session.RunAsync(async page =>
        {
            await session.GotoStartAsync();
            await session.ChooseFileAsync(path);
            var result = page.Locator("#result");
            await Expect(result.Locator(".message-error")).ToHaveCountAsync(1);
            await Expect(result.Locator(".message-error")).ToHaveTextAsync(message);
            await Expect(result.Locator(".message-error svg")).ToHaveCountAsync(1);
            await Expect(result.Locator(".tile, .rule-chip, table")).ToHaveCountAsync(0);
        });
    }

    private static string CreateFile(TestFiles files, string name) => name switch
    {
        "notes.txt" => files.Text(name, "hello"),
        "big.csv" => files.Bytes(name, ValidRowsOfSize(TooBigBytes)),
        "empty.csv" => files.Bytes(name, Array.Empty<byte>()),
        "header.csv" => files.Text(name, Header),
        "missing.csv" => files.Text(name, "invoice_number,vendor,date,net,total\nINV-1,A,2024-01-15,1.00,1.00\n"),
        "quote.csv" => files.Text(name, Header + "INV-1,\"Open,2024-01-15,1.00,0.21,1.21\n"),
        _ => throw new ArgumentOutOfRangeException(nameof(name), name, "unknown file"),
    };

    /// <summary>Valid rows, the last vendor padded so that the file has exactly this many bytes.</summary>
    private static byte[] ValidRowsOfSize(int size)
    {
        var content = new StringBuilder(Header);
        const string row = "INV-{0},{1},2024-01-15,100.00,21.00,121.00\n";
        for (var i = 1; ; i++)
        {
            var withoutVendor = string.Format(row, i, "").Length;
            var left = size - content.Length;
            if (left <= 2 * withoutVendor + 8)
            {
                content.AppendFormat(row, i, new string('A', left - withoutVendor));
                break;
            }
            content.AppendFormat(row, i, "Vendor A");
        }
        var bytes = Encoding.UTF8.GetBytes(content.ToString());
        if (bytes.Length != size) throw new InvalidOperationException($"size {bytes.Length} is not {size}");
        return bytes;
    }
}
