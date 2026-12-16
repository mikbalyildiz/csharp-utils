using CSharp.Extensions;

namespace CSharp.Extensions.Tests;

public class DateTimeExtensionsTests
{
    // Tuesday, 1 December 2026, 14:35
    private static readonly DateTime Sample = new(2026, 12, 1, 14, 35, 10);

    [Fact]
    public void Day_boundaries()
    {
        Assert.Equal(new DateTime(2026, 12, 1), Sample.StartOfDay());
        Assert.Equal(new DateTime(2026, 12, 1, 23, 59, 59).AddTicks(9_999_999), Sample.EndOfDay());
    }

    [Fact]
    public void StartOfWeek_is_monday()
    {
        Assert.Equal(new DateTime(2026, 11, 30), Sample.StartOfWeek());
        Assert.Equal(new DateTime(2026, 11, 30), new DateTime(2026, 11, 30).StartOfWeek());
        Assert.Equal(new DateTime(2026, 11, 30), new DateTime(2026, 12, 6).StartOfWeek());
        Assert.Equal(new DateTime(2026, 11, 29), Sample.StartOfWeek(DayOfWeek.Sunday));
    }

    [Fact]
    public void Month_boundaries()
    {
        Assert.Equal(new DateTime(2026, 12, 1), Sample.StartOfMonth());
        Assert.Equal(new DateTime(2027, 1, 1).AddTicks(-1), Sample.EndOfMonth());
        Assert.Equal(29, new DateTime(2028, 2, 10).EndOfMonth().Day);
    }

    [Fact]
    public void IsWeekend()
    {
        Assert.False(Sample.IsWeekend());
        Assert.True(new DateTime(2026, 12, 5).IsWeekend());
        Assert.True(new DateTime(2026, 12, 6).IsWeekend());
    }

    [Fact]
    public void AddBusinessDays_skips_weekends()
    {
        var friday = new DateTime(2026, 12, 4);
        Assert.Equal(new DateTime(2026, 12, 7), friday.AddBusinessDays(1));
        Assert.Equal(new DateTime(2026, 12, 11), friday.AddBusinessDays(5));
        Assert.Equal(new DateTime(2026, 12, 3), friday.AddBusinessDays(-1));
        Assert.Equal(friday, friday.AddBusinessDays(0));
    }

    [Fact]
    public void Age_counts_full_years()
    {
        var birth = new DateTime(1998, 12, 2);
        Assert.Equal(27, birth.Age(Sample));
        Assert.Equal(28, birth.Age(new DateTime(2026, 12, 2)));
    }

    [Fact]
    public void ToUnixSeconds()
    {
        Assert.Equal(0, new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).ToUnixSeconds());
        Assert.Equal(1_800_000_000, DateTimeOffset.FromUnixTimeSeconds(1_800_000_000).UtcDateTime.ToUnixSeconds());
    }

    [Theory]
    [InlineData(-20, "az önce")]
    [InlineData(-300, "5 dakika önce")]
    [InlineData(-7200, "2 saat önce")]
    [InlineData(-259200, "3 gün önce")]
    [InlineData(-5184000, "2 ay önce")]
    [InlineData(-63072000, "2 yıl önce")]
    [InlineData(600, "10 dakika sonra")]
    [InlineData(30, "birazdan")]
    public void ToRelativeTr(int offsetSeconds, string expected) =>
        Assert.Equal(expected, Sample.AddSeconds(offsetSeconds).ToRelativeTr(Sample));
}
