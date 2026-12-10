using System.Globalization;

namespace Butce.Core;

/// <summary>A calendar month, written as yyyy-MM on the command line.</summary>
public readonly record struct YearMonth(int Year, int Month)
{
    private static readonly string[] TurkishNames =
    {
        "Ocak", "Şubat", "Mart", "Nisan", "Mayıs", "Haziran",
        "Temmuz", "Ağustos", "Eylül", "Ekim", "Kasım", "Aralık",
    };

    public static YearMonth From(DateOnly date) => new(date.Year, date.Month);

    public YearMonth Previous() => Month == 1 ? new(Year - 1, 12) : new(Year, Month - 1);

    public static bool TryParse(string? text, out YearMonth result)
    {
        result = default;
        if (DateTime.TryParseExact(text, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
        {
            result = new YearMonth(dt.Year, dt.Month);
            return true;
        }
        return false;
    }

    public string DisplayName => $"{TurkishNames[Month - 1]} {Year}";

    public override string ToString() => $"{Year:D4}-{Month:D2}";
}
