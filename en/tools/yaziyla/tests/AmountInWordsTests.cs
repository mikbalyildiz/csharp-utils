using Xunit;

namespace Yaziyla.Tests;

public class AmountInWordsTests
{
    [Theory]
    [InlineData(0, "sıfır")]
    [InlineData(7, "yedi")]
    [InlineData(10, "on")]
    [InlineData(19, "on dokuz")]
    [InlineData(100, "yüz")]
    [InlineData(101, "yüz bir")]
    [InlineData(200, "iki yüz")]
    [InlineData(1000, "bin")]
    [InlineData(1001, "bin bir")]
    [InlineData(1250, "bin iki yüz elli")]
    [InlineData(2000, "iki bin")]
    [InlineData(11_000, "on bir bin")]
    [InlineData(100_000, "yüz bin")]
    [InlineData(1_000_000, "bir milyon")]
    [InlineData(1_001_000, "bir milyon bin")]
    [InlineData(2_500_000_000, "iki milyar beş yüz milyon")]
    public void Number_spells_out_turkish(long value, string expected) =>
        Assert.Equal(expected, AmountInWords.Number(value));

    [Fact]
    public void Money_writes_lira_and_kurus() =>
        Assert.Equal("Yalnız bin iki yüz elli Türk lirası elli kuruş", AmountInWords.Money(1250.50m));

    [Fact]
    public void Money_without_kurus() =>
        Assert.Equal("Yalnız yüz Türk lirası", AmountInWords.Money(100m));

    [Fact]
    public void Money_only_kurus() =>
        Assert.Equal("Yalnız doksan dokuz kuruş", AmountInWords.Money(0.99m));

    [Fact]
    public void Money_zero() =>
        Assert.Equal("Yalnız sıfır Türk lirası", AmountInWords.Money(0m));

    [Fact]
    public void Money_rounds_half_away_from_zero() =>
        Assert.Equal("Yalnız bir Türk lirası bir kuruş", AmountInWords.Money(1.005m));

    [Fact]
    public void Money_joined_and_upper_for_cheques() =>
        Assert.Equal("YALNIZ BİNİKİYÜZELLİ TÜRK LİRASI",
            AmountInWords.Money(1250m, options: new WordsOptions(Joined: true, Upper: true)));

    [Fact]
    public void Money_in_euro_without_prefix() =>
        Assert.Equal("on avro beş sent",
            AmountInWords.Money(10.05m, Currency.Eur, new WordsOptions(Prefix: false)));

    [Fact]
    public void Money_rejects_negative() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => AmountInWords.Money(-1m));

    [Theory]
    [InlineData("1250,50", 1250.50)]
    [InlineData("1.250,50", 1250.50)]
    [InlineData("1250.50", 1250.50)]
    [InlineData("1.500", 1500)]
    [InlineData("1.5", 1.5)]
    [InlineData("1.250.000", 1250000)]
    [InlineData(" 99,9 ₺ ", 99.9)]
    [InlineData("75 TL", 75)]
    public void TryParse_accepts_common_notations(string text, double expected)
    {
        Assert.True(AmountInWords.TryParse(text, out decimal amount));
        Assert.Equal((decimal)expected, amount);
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("12,34,56")]
    public void TryParse_rejects_garbage(string text) =>
        Assert.False(AmountInWords.TryParse(text, out _));
}
