using System.Globalization;
using CSharp.Extensions;

namespace CSharp.Extensions.Tests;

public class NumberExtensionsTests
{
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    [Fact]
    public void IsBetween_is_inclusive()
    {
        Assert.True(5.IsBetween(1, 5));
        Assert.True(1.IsBetween(1, 5));
        Assert.False(6.IsBetween(1, 5));
        Assert.True(new DateTime(2026, 6, 1).IsBetween(new DateTime(2026, 1, 1), new DateTime(2026, 12, 31)));
    }

    [Theory]
    [InlineData(0L, "0 B")]
    [InlineData(1023L, "1023 B")]
    [InlineData(1536L, "1,5 KB")]
    [InlineData(1048576L, "1 MB")]
    [InlineData(5_368_709_120L, "5 GB")]
    public void ToFileSize(long bytes, string expected) =>
        Assert.Equal(expected, bytes.ToFileSize(Tr));

    [Theory]
    [InlineData(1, "1'inci")]
    [InlineData(2, "2'nci")]
    [InlineData(3, "3'üncü")]
    [InlineData(6, "6'ncı")]
    [InlineData(9, "9'uncu")]
    [InlineData(10, "10'uncu")]
    [InlineData(40, "40'ıncı")]
    [InlineData(90, "90'ıncı")]
    [InlineData(100, "100'üncü")]
    [InlineData(1000, "1000'inci")]
    [InlineData(23, "23'üncü")]
    public void ToOrdinalTr_as_word(int value, string expected) =>
        Assert.Equal(expected, value.ToOrdinalTr(asWord: true));

    [Fact]
    public void ToOrdinalTr_numeric() => Assert.Equal("23.", 23.ToOrdinalTr());

    [Fact]
    public void RoundTo_rounds_half_away_from_zero()
    {
        Assert.Equal(2.35m, 2.345m.RoundTo());
        Assert.Equal(-2.35m, (-2.345m).RoundTo());
        Assert.Equal(3.0, 2.5.RoundTo(0));
    }
}
