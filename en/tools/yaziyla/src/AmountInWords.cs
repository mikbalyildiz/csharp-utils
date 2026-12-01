using System.Globalization;
using System.Text;

namespace Yaziyla;

/// <summary>A currency's main and fractional unit, as written in Turkish.</summary>
public sealed record Currency(string Code, string Unit, string SubUnit)
{
    /// <summary>Turkish lira and kuruş.</summary>
    public static readonly Currency Try = new("TRY", "Türk lirası", "kuruş");

    /// <summary>US dollar and cent.</summary>
    public static readonly Currency Usd = new("USD", "Amerikan doları", "sent");

    /// <summary>Euro and cent.</summary>
    public static readonly Currency Eur = new("EUR", "avro", "sent");

    /// <summary>Finds a currency by its ISO code (TRY, USD, EUR), ignoring case.</summary>
    public static Currency? FromCode(string code) => code.ToUpperInvariant() switch
    {
        "TRY" or "TL" => Try,
        "USD" => Usd,
        "EUR" => Eur,
        _ => null,
    };
}

/// <summary>How the words are laid out.</summary>
/// <param name="Prefix">Starts with "Yalnız", as invoices and cheques do.</param>
/// <param name="Joined">Writes the number words without spaces ("binikiyüzelli"), the way cheques are filled in so nothing can be inserted.</param>
/// <param name="Upper">Upper case with Turkish rules ("İKİ YÜZ").</param>
public sealed record WordsOptions(bool Prefix = true, bool Joined = false, bool Upper = false);

/// <summary>Writes numbers and money amounts out in Turkish words.</summary>
public static class AmountInWords
{
    private static readonly string[] Ones = ["", "bir", "iki", "üç", "dört", "beş", "altı", "yedi", "sekiz", "dokuz"];
    private static readonly string[] Tens = ["", "on", "yirmi", "otuz", "kırk", "elli", "altmış", "yetmiş", "seksen", "doksan"];
    private static readonly string[] Scales = ["", "bin", "milyon", "milyar", "trilyon"];

    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    /// <summary>The largest amount that can be written: just under one quadrillion.</summary>
    public const decimal MaxAmount = 999_999_999_999_999.99m;

    /// <summary>
    /// Spells out a whole number: 1250 → "bin iki yüz elli". Turkish never says
    /// "bir yüz" or "bir bin", so 100 is "yüz" and 1000 is "bin".
    /// </summary>
    public static string Number(long value)
    {
        if (value < 0)
            throw new ArgumentOutOfRangeException(nameof(value), "Negative numbers are not supported.");
        if (value == 0)
            return "sıfır";

        var parts = new List<string>();
        for (int scale = 0; value > 0; scale++, value /= 1000)
        {
            int group = (int)(value % 1000);
            if (group == 0)
                continue;
            if (scale >= Scales.Length)
                throw new ArgumentOutOfRangeException(nameof(value), "The number is too large.");

            // "bin", not "bir bin"; but "bir milyon" keeps its "bir".
            string words = scale == 1 && group == 1 ? "" : BelowThousand(group);
            parts.Insert(0, (words + " " + Scales[scale]).Trim());
        }
        return string.Join(" ", parts);
    }

    /// <summary>
    /// Writes a money amount the way Turkish invoices do:
    /// 1250.50 → "Yalnız bin iki yüz elli Türk lirası elli kuruş".
    /// The amount is rounded to two decimals, halves away from zero.
    /// </summary>
    public static string Money(decimal amount, Currency? currency = null, WordsOptions? options = null)
    {
        currency ??= Currency.Try;
        options ??= new WordsOptions();

        if (amount < 0)
            throw new ArgumentOutOfRangeException(nameof(amount), "Negative amounts are not supported.");
        amount = Math.Round(amount, 2, MidpointRounding.AwayFromZero);
        if (amount > MaxAmount)
            throw new ArgumentOutOfRangeException(nameof(amount), "The amount is too large.");

        long whole = (long)decimal.Truncate(amount);
        int cents = (int)((amount - whole) * 100);

        var sb = new StringBuilder();
        if (options.Prefix)
            sb.Append("Yalnız ");
        if (whole > 0 || cents == 0)
            sb.Append(Words(Number(whole), options)).Append(' ').Append(currency.Unit);
        if (cents > 0)
        {
            if (whole > 0)
                sb.Append(' ');
            sb.Append(Words(Number(cents), options)).Append(' ').Append(currency.SubUnit);
        }

        string text = sb.ToString();
        return options.Upper ? text.ToUpper(Turkish) : text;
    }

    /// <summary>
    /// Parses an amount written either the Turkish way ("1.250,50") or with a
    /// decimal point ("1250.50"). A single dot followed by exactly three digits
    /// is read as a thousands separator, so "1.500" is one thousand five hundred.
    /// </summary>
    public static bool TryParse(string text, out decimal amount)
    {
        string s = text.Trim().Replace(" ", "").Replace("₺", "").Replace("TL", "", StringComparison.OrdinalIgnoreCase);

        if (s.Contains(','))
            return decimal.TryParse(s, NumberStyles.Number, Turkish, out amount);

        int dot = s.LastIndexOf('.');
        bool thousands = dot >= 0 && s.Length - dot - 1 == 3;
        if (thousands)
            s = s.Replace(".", "");
        return decimal.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, out amount);
    }

    private static string BelowThousand(int n)
    {
        int hundreds = n / 100, tens = n / 10 % 10, ones = n % 10;
        var words = new List<string>(4);
        if (hundreds > 0)
        {
            if (hundreds > 1)
                words.Add(Ones[hundreds]);
            words.Add("yüz");
        }
        if (tens > 0)
            words.Add(Tens[tens]);
        if (ones > 0)
            words.Add(Ones[ones]);
        return string.Join(" ", words);
    }

    private static string Words(string spaced, WordsOptions options) =>
        options.Joined ? spaced.Replace(" ", "") : spaced;
}
