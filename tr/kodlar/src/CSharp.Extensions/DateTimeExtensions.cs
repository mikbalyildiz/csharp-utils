namespace CSharp.Extensions;

/// <summary><see cref="DateTime"/> için extension metotlar.</summary>
/// <remarks>Haftalar, Türkiye'de ve Avrupa'nın çoğunda olduğu gibi pazartesi başlar.</remarks>
public static class DateTimeExtensions
{
    /// <summary>Aynı günün başlangıcındaki gece yarısı.</summary>
    public static DateTime StartOfDay(this DateTime value) => value.Date;

    /// <summary>Aynı günün son tick'i (23:59:59.9999999).</summary>
    public static DateTime EndOfDay(this DateTime value) => value.Date.AddDays(1).AddTicks(-1);

    /// <summary>Aynı haftanın pazartesi günü gece yarısı.</summary>
    public static DateTime StartOfWeek(this DateTime value, DayOfWeek firstDay = DayOfWeek.Monday)
    {
        var diff = (7 + (value.DayOfWeek - firstDay)) % 7;
        return value.Date.AddDays(-diff);
    }

    /// <summary>Ayın ilk günü gece yarısı.</summary>
    public static DateTime StartOfMonth(this DateTime value) =>
        new(value.Year, value.Month, 1, 0, 0, 0, value.Kind);

    /// <summary>Ayın son gününün son tick'i.</summary>
    public static DateTime EndOfMonth(this DateTime value) =>
        value.StartOfMonth().AddMonths(1).AddTicks(-1);

    /// <summary>Cumartesi ve pazar günleri true.</summary>
    public static bool IsWeekend(this DateTime value) =>
        value.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;

    /// <summary>
    /// Hafta sonlarını atlayarak iş günü ekler (negatif sayıyla çıkarır).
    /// Resmî tatiller hesaba katılmaz.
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

    /// <summary><paramref name="today"/> tarihindeki tam yıl olarak yaş (varsayılan bugün).</summary>
    public static int Age(this DateTime birthDate, DateTime? today = null)
    {
        var reference = (today ?? DateTime.Today).Date;
        var age = reference.Year - birthDate.Year;
        if (birthDate.Date > reference.AddYears(-age))
            age--;
        return age;
    }

    /// <summary>1970-01-01 UTC'den bu yana geçen saniye. Yerel saatler önce dönüştürülür.</summary>
    public static long ToUnixSeconds(this DateTime value) =>
        new DateTimeOffset(value.Kind == DateTimeKind.Unspecified
            ? DateTime.SpecifyKind(value, DateTimeKind.Utc)
            : value).ToUnixTimeSeconds();

    /// <summary>
    /// <paramref name="now"/> ile arasındaki farkı Türkçe anlatır:
    /// "az önce", "5 dakika önce", "3 gün sonra" gibi.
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
