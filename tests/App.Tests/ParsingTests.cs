namespace App.Tests;

public class ParsingTests
{
    private const string Header = "invoice_number,vendor,date,net,vat,total";

    [Fact]
    public void AC01_quoted_comma_is_one_value()
    {
        var p = JsValidator.ParseCsv(Header + "\nINV-1,\"Globex, Inc.\",2024-01-18,250.50,52.61,303.11");
        Assert.True(p.Ok);
        Assert.Equal(new[] { "INV-1", "Globex, Inc.", "2024-01-18", "250.50", "52.61", "303.11" }, p.Records![1].Values);
    }

    [Fact]
    public void AC01_doubled_quote_becomes_one_quote()
    {
        var p = JsValidator.ParseCsv(Header + "\nINV-1,\"Say \"\"hi\"\"\",2024-01-18,1.00,0.00,1.00");
        Assert.Equal("Say \"hi\"", p.Records![1].Values[1]);
        var v = JsValidator.ValidateCsv(Header + "\nINV-1,\"Say \"\"hi\"\"\",2024-01-18,1.00,0.00,1.00");
        Assert.Equal("checked", v.Status);
    }

    [Fact]
    public void AC01_line_break_inside_quotes_gives_rows_2_and_4()
    {
        var p = JsValidator.ParseCsv(Header + "\nINV-1,\"Line one\nline two\",2024-01-18,1.00,0.00,1.00\nINV-2,B,2024-01-18,1.00,0.00,1.00");
        Assert.Equal(3, p.Records!.Count);
        Assert.Equal(2, p.Records[1].Line);
        Assert.Equal("Line one\nline two", p.Records[1].Values[1]);
        Assert.Equal(4, p.Records[2].Line);
        Assert.Equal("INV-2", p.Records[2].Values[0]);
    }

    [Fact]
    public void AC01_bom_crlf_and_final_crlf_give_one_row()
    {
        var text = "﻿" + Header + "\r\nINV-1,Acme,2024-01-18,1.00,0.00,1.00\r\n";
        var v = JsValidator.ValidateCsv(text);
        Assert.Equal("checked", v.Status);
        Assert.Equal(1, v.Summary!.TotalRows);
        Assert.Empty(v.Errors);
        var p = JsValidator.ParseCsv(text);
        Assert.Equal("invoice_number", p.Records![0].Values[0]);
        Assert.Equal(2, p.Records.Count);
    }

    [Fact]
    public void AC01_THR03_unclosed_quote_is_a_file_error_with_the_start_row()
    {
        var v = JsValidator.ValidateCsv(Header + "\nINV-1,\"Acme,2024-01-18,1.00,0.00,1.00");
        Assert.Equal("file-error", v.Status);
        Assert.Equal("The file could not be read: a quoted field that starts in row 2 is not closed.", v.Message);
        Assert.Null(v.Summary);
        Assert.Empty(v.Errors);
    }

    [Fact]
    public void AC01_blank_lines_are_skipped_but_counted()
    {
        var p = JsValidator.ParseCsv(Header + "\n\n   \nINV-1,A,2024-01-18,1.00,0.00,1.00\n");
        Assert.Equal(new[] { 1, 4 }, p.Records!.Select(r => r.Line).ToArray());
    }
}
