using Butce.Cli;
using Butce.Core;

namespace Butce.Tests;

public class ParsingTests
{
    [Fact]
    public void Parse_SeparatesPositionalsAndOptions()
    {
        var args = ParsedArgs.Parse(new[] { "ekle", "gider", "250", "market", "haftalık alışveriş", "--tarih", "2026-12-05" });

        Assert.Equal("ekle", args.Command);
        Assert.Equal(new[] { "ekle", "gider", "250", "market", "haftalık alışveriş" }, args.Positionals);
        Assert.Equal("2026-12-05", args.Option("tarih"));
    }

    [Fact]
    public void Parse_AcceptsOptionsAnywhereAndEqualsSyntax()
    {
        var args = ParsedArgs.Parse(new[] { "--veri", "x.json", "rapor", "--ay=2026-12" });

        Assert.Equal("rapor", args.Command);
        Assert.Equal("x.json", args.Option("veri"));
        Assert.Equal("2026-12", args.Option("ay"));
    }

    [Fact]
    public void Parse_FlagWithoutValueIsEmpty()
    {
        var args = ParsedArgs.Parse(new[] { "liste", "--hepsi" });

        Assert.True(args.Has("hepsi"));
        Assert.Equal(string.Empty, args.Option("hepsi"));
    }

    [Theory]
    [InlineData("250", 250)]
    [InlineData("250.75", 250.75)]
    [InlineData("250,75", 250.75)]
    [InlineData("1.234,50", 1234.50)]
    [InlineData("₺99", 99)]
    public void Money_TryParse_AcceptsCommonForms(string text, decimal expected)
    {
        Assert.True(Money.TryParse(text, out var amount));
        Assert.Equal(expected, amount);
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("-5")]
    [InlineData("0")]
    public void Money_TryParse_RejectsInvalid(string text) => Assert.False(Money.TryParse(text, out _));

    [Theory]
    [InlineData(1234.5, "₺1.234,50")]
    [InlineData(0, "₺0,00")]
    [InlineData(1000000, "₺1.000.000,00")]
    [InlineData(-42.1, "-₺42,10")]
    public void Money_Format_UsesTurkishConventions(decimal amount, string expected) =>
        Assert.Equal(expected, Money.Format(amount));

    [Fact]
    public void YearMonth_ParsesAndStepsBackAcrossYears()
    {
        Assert.True(YearMonth.TryParse("2026-01", out var month));
        Assert.Equal(new YearMonth(2025, 12), month.Previous());
        Assert.Equal("Aralık 2025", month.Previous().DisplayName);
        Assert.False(YearMonth.TryParse("2026-13", out _));
    }
}
