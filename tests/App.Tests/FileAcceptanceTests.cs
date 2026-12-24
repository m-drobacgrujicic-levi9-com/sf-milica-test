namespace App.Tests;

public class FileAcceptanceTests
{
    [Theory]
    [InlineData("invoices.csv", 2048)]
    [InlineData("INVOICES.CSV", 2048)]
    [InlineData("invoices.csv", 10485760)]
    public void AC12_THR03_accepted(string name, long size)
    {
        Assert.Equal(new FileCheck(true, null), JsValidator.CheckFile(name, size));
    }

    [Theory]
    [InlineData("invoices.xlsx", 2048, "Only .csv files can be checked.")]
    [InlineData("invoices.csv.txt", 2048, "Only .csv files can be checked.")]
    [InlineData("invoices.csv", 10485761, "The file is larger than 10 MB and was not checked.")]
    public void AC12_THR03_refused(string name, long size, string message)
    {
        Assert.Equal(new FileCheck(false, message), JsValidator.CheckFile(name, size));
    }
}
