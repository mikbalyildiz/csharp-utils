using System.Globalization;

namespace Yedekle;

/// <summary>Human-friendly formatting for sizes and durations.</summary>
public static class Format
{
    private static readonly string[] Units = { "B", "KB", "MB", "GB", "TB" };

    public static string Bytes(long bytes)
    {
        double value = bytes;
        var unit = 0;
        while (value >= 1024 && unit < Units.Length - 1)
        {
            value /= 1024;
            unit++;
        }
        return unit == 0
            ? $"{bytes} B"
            : value.ToString("0.0", CultureInfo.InvariantCulture) + " " + Units[unit];
    }

    public static string Duration(TimeSpan span) =>
        span.TotalSeconds < 60
            ? span.TotalSeconds.ToString("0.00", CultureInfo.InvariantCulture) + " sn"
            : $"{(int)span.TotalMinutes} dk {span.Seconds} sn";
}
