namespace CSharp.Extensions;

/// <summary>Extension methods for <see cref="DateTime"/>.</summary>
/// <remarks>Weeks start on Monday, as they do in Turkey and most of Europe.</remarks>
public static class DateTimeExtensions
{
    /// <summary>Midnight at the start of the same day.</summary>
    public static DateTime StartOfDay(this DateTime value) => value.Date;

    /// <summary>The last tick of the same day (23:59:59.9999999).</summary>
    public static DateTime EndOfDay(this DateTime value) => value.Date.AddDays(1).AddTicks(-1);

    /// <summary>Midnight on the Monday of the same week.</summary>
    public static DateTime StartOfWeek(this DateTime value, DayOfWeek firstDay = DayOfWeek.Monday)
    {
        var diff = (7 + (value.DayOfWeek - firstDay)) % 7;
        return value.Date.AddDays(-diff);
    }

    /// <summary>Midnight on the first day of the month.</summary>
    public static DateTime StartOfMonth(this DateTime value) =>
        new(value.Year, value.Month, 1, 0, 0, 0, value.Kind);

    /// <summary>The last tick of the last day of the month.</summary>
    public static DateTime EndOfMonth(this DateTime value) =>
        value.StartOfMonth().AddMonths(1).AddTicks(-1);

    /// <summary>True on Saturday and Sunday.</summary>
    public static bool IsWeekend(this DateTime value) =>
        value.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;

    /// <summary>
    /// Adds (or with a negative number, subtracts) working days, skipping
    /// weekends. Public holidays are not considered.
    /// </summary>
    public static DateTime AddBusinessDays(this DateTime value, int days)
    {
        var step = Math.Sign(days);
        var remaining = Math.Abs(days);
        var result = value;

        while (remaining > 0)
        {
            result = result.AddDays(step);
            if (!result.IsWeekend())
                remaining--;
        }
        return result;
    }

    /// <summary>Age in whole years on <paramref name="today"/> (defaults to today).</summary>
    public static int Age(this DateTime birthDate, DateTime? today = null)
    {
        var reference = (today ?? DateTime.Today).Date;
        var age = reference.Year - birthDate.Year;
        if (birthDate.Date > reference.AddYears(-age))
            age--;
        return age;
    }

    /// <summary>Seconds since 1970-01-01 UTC. Local times are converted first.</summary>
    public static long ToUnixSeconds(this DateTime value) =>
        new DateTimeOffset(value.Kind == DateTimeKind.Unspecified
            ? DateTime.SpecifyKind(value, DateTimeKind.Utc)
            : value).ToUnixTimeSeconds();

    /// <summary>
    /// Describes the distance to <paramref name="now"/> in Turkish:
    /// "az önce", "5 dakika önce", "3 gün sonra" and so on.
    /// </summary>
    public static string ToRelativeTr(this DateTime value, DateTime? now = null)
    {
        var span = (now ?? DateTime.Now) - value;
        var isPast = span >= TimeSpan.Zero;
        var suffix = isPast ? "önce" : "sonra";
        span = span.Duration();

        if (span.TotalSeconds < 60)
            return isPast ? "az önce" : "birazdan";
        if (span.TotalMinutes < 60)
            return $"{(int)span.TotalMinutes} dakika {suffix}";
        if (span.TotalHours < 24)
            return $"{(int)span.TotalHours} saat {suffix}";
        if (span.TotalDays < 30)
            return $"{(int)span.TotalDays} gün {suffix}";
        if (span.TotalDays < 365)
            return $"{(int)(span.TotalDays / 30)} ay {suffix}";
        return $"{(int)(span.TotalDays / 365)} yıl {suffix}";
    }
}
