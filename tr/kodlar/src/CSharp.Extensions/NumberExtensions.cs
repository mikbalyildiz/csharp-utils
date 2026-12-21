using System.Globalization;

namespace CSharp.Extensions;

/// <summary>Sayılar için extension metotlar.</summary>
public static class NumberExtensions
{
    private static readonly string[] SizeUnits = { "B", "KB", "MB", "GB", "TB", "PB" };

    /// <summary><paramref name="min"/> ≤ değer ≤ <paramref name="max"/> olduğunda true.</summary>
    public static bool IsBetween<T>(this T value, T min, T max) where T : IComparable<T> =>
        value.CompareTo(min) >= 0 && value.CompareTo(max) <= 0;

    /// <summary>
    /// Bayt sayısını 1024'lük adımlarla kısa, okunabilir bir boyuta çevirir;
    /// örneğin Türkçe kültürde <c>1536L.ToFileSize()</c> → <c>"1,5 KB"</c>.
    /// </summary>
    public static string ToFileSize(this long bytes, CultureInfo? culture = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(bytes);

        double size = bytes;
        var unit = 0;
        while (size >= 1024 && unit < SizeUnits.Length - 1)
        {
            size /= 1024;
            unit++;
        }

        var format = unit == 0 ? "0" : "0.#";
        return $"{size.ToString(format, culture ?? CultureInfo.CurrentCulture)} {SizeUnits[unit]}";
    }

    /// <summary>
    /// Rakamla Türkçe sıra sayısı: 1 → "1.", 23 → "23.".
    /// <paramref name="asWord"/> ile ek biçimini kullanır: 1 → "1'inci", 6 → "6'ncı".
    /// </summary>
    public static string ToOrdinalTr(this int value, bool asWord = false)
    {
        if (!asWord)
            return $"{value}.";
        return $"{value}'{OrdinalSuffix(value)}";
    }

    /// <summary><paramref name="decimals"/> basamağa yuvarlar, yarımları sıfırdan uzağa (okulda öğrenilen yuvarlama).</summary>
    public static decimal RoundTo(this decimal value, int decimals = 2) =>
        Math.Round(value, decimals, MidpointRounding.AwayFromZero);

    /// <inheritdoc cref="RoundTo(decimal, int)"/>
    public static double RoundTo(this double value, int decimals = 2) =>
        Math.Round(value, decimals, MidpointRounding.AwayFromZero);

    // Türkçe sıra sayısı ekleri, sayının sıfır olmayan son kısmının
    // okunuşundaki ünlü uyumuna göre seçilir.
    private static string OrdinalSuffix(int value)
    {
        var n = Math.Abs(value);
        if (n == 0)
            return "ıncı";

        // Daha büyük yuvarlak sayılar basamak adlarıyla okunur.
        if (n % 1_000_000 == 0) return "uncu";  // milyon
        if (n % 1000 == 0) return "inci";       // bin
        if (n % 100 == 0) return "üncü";        // yüz

        if (n % 10 == 0)
        {
            return (n % 100 / 10) switch
            {
                1 => "uncu",  // on
                2 => "nci",   // yirmi
                3 => "uncu",  // otuz
                4 => "ıncı",  // kırk
                5 => "nci",   // elli
                6 => "ıncı",  // altmış
                7 => "inci",  // yetmiş
                8 => "inci",  // seksen
                _ => "ıncı",  // doksan
            };
        }

        return (n % 10) switch
        {
            1 => "inci",  // bir
            2 => "nci",   // iki
            3 => "üncü",  // üç
            4 => "üncü",  // dört
            5 => "inci",  // beş
            6 => "ncı",   // altı
            7 => "nci",   // yedi
            8 => "inci",  // sekiz
            _ => "uncu",  // dokuz
        };
    }
}
