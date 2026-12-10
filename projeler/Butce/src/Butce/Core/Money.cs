using System.Globalization;

namespace Butce.Core;

/// <summary>
/// Turkish money formatting and lenient amount parsing. Formatting is done with an
/// explicit NumberFormatInfo so output does not depend on ICU data being installed.
/// </summary>
public static class Money
{
    public static readonly NumberFormatInfo TurkishNumbers = new()
    {
        NumberDecimalSeparator = ",",
        NumberGroupSeparator = ".",
        PercentDecimalSeparator = ",",
        PercentGroupSeparator = ".",
        NegativeSign = "-",
    };

    /// <summary>Formats an amount as ₺1.234,50.</summary>
    public static string Format(decimal amount)
    {
        var body = Math.Abs(amount).ToString("#,##0.00", TurkishNumbers);
        return amount < 0 ? $"-₺{body}" : $"₺{body}";
    }

    /// <summary>Formats a ratio (0.25) as %25,0.</summary>
    public static string Percent(decimal ratio) =>
        "%" + (ratio * 100m).ToString("0.0", TurkishNumbers);

    /// <summary>
    /// Parses "250", "250.75", "250,75" or "1.234,50". When both separators are present
    /// the Turkish convention (dot for thousands, comma for decimals) is assumed.
    /// </summary>
    public static bool TryParse(string? text, out decimal amount)
    {
        amount = 0;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var s = text.Trim().Replace("₺", string.Empty).Replace("TL", string.Empty, StringComparison.OrdinalIgnoreCase).Trim();
        if (s.Contains(',') && s.Contains('.'))
        {
            s = s.Replace(".", string.Empty);
        }
        s = s.Replace(',', '.');

        return decimal.TryParse(s, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out amount)
               && amount > 0;
    }
}
