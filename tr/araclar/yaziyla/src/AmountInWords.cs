using System.Globalization;
using System.Text;

namespace Yaziyla;

/// <summary>Bir para biriminin ana ve küçük birimi, Türkçe yazıldığı haliyle.</summary>
public sealed record Currency(string Code, string Unit, string SubUnit)
{
    /// <summary>Türk lirası ve kuruş.</summary>
    public static readonly Currency Try = new("TRY", "Türk lirası", "kuruş");

    /// <summary>Amerikan doları ve sent.</summary>
    public static readonly Currency Usd = new("USD", "Amerikan doları", "sent");

    /// <summary>Avro ve sent.</summary>
    public static readonly Currency Eur = new("EUR", "avro", "sent");

    /// <summary>Bir para birimini ISO koduyla (TRY, USD, EUR) bulur, büyük/küçük harf fark etmez.</summary>
    public static Currency? FromCode(string code) => code.ToUpperInvariant() switch
    {
        "TRY" or "TL" => Try,
        "USD" => Usd,
        "EUR" => Eur,
        _ => null,
    };
}

/// <summary>Kelimelerin nasıl yazılacağı.</summary>
/// <param name="Prefix">Faturalarda ve çeklerde olduğu gibi "Yalnız" ile başlar.</param>
/// <param name="Joined">Sayı kelimelerini boşluksuz yazar ("binikiyüzelli"); çekler araya bir şey eklenemesin diye böyle doldurulur.</param>
/// <param name="Upper">Türkçe kurallarla büyük harf ("İKİ YÜZ").</param>
public sealed record WordsOptions(bool Prefix = true, bool Joined = false, bool Upper = false);

/// <summary>Sayıları ve para tutarlarını Türkçe yazıyla yazar.</summary>
public static class AmountInWords
{
    private static readonly string[] Ones = ["", "bir", "iki", "üç", "dört", "beş", "altı", "yedi", "sekiz", "dokuz"];
    private static readonly string[] Tens = ["", "on", "yirmi", "otuz", "kırk", "elli", "altmış", "yetmiş", "seksen", "doksan"];
    private static readonly string[] Scales = ["", "bin", "milyon", "milyar", "trilyon"];

    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    /// <summary>Yazılabilecek en büyük tutar: bir katrilyonun hemen altı.</summary>
    public const decimal MaxAmount = 999_999_999_999_999.99m;

    /// <summary>
    /// Bir tam sayıyı yazıyla yazar: 1250 → "bin iki yüz elli". Türkçede asla
    /// "bir yüz" ya da "bir bin" denmez; 100 "yüz", 1000 "bin" olur.
    /// </summary>
    public static string Number(long value)
    {
        if (value < 0)
            throw new ArgumentOutOfRangeException(nameof(value), "Negatif sayılar desteklenmiyor.");
        if (value == 0)
            return "sıfır";

        var parts = new List<string>();
        for (int scale = 0; value > 0; scale++, value /= 1000)
        {
            int group = (int)(value % 1000);
            if (group == 0)
                continue;
            if (scale >= Scales.Length)
                throw new ArgumentOutOfRangeException(nameof(value), "Sayı çok büyük.");

            // "bir bin" değil "bin"; ama "bir milyon" "bir"ini korur.
            string words = scale == 1 && group == 1 ? "" : BelowThousand(group);
            parts.Insert(0, (words + " " + Scales[scale]).Trim());
        }
        return string.Join(" ", parts);
    }

    /// <summary>
    /// Bir para tutarını Türk faturalarındaki gibi yazar:
    /// 1250.50 → "Yalnız bin iki yüz elli Türk lirası elli kuruş".
    /// Tutar iki ondalığa, yarımlar sıfırdan uzağa yuvarlanır.
    /// </summary>
    public static string Money(decimal amount, Currency? currency = null, WordsOptions? options = null)
    {
        currency ??= Currency.Try;
        options ??= new WordsOptions();

        if (amount < 0)
            throw new ArgumentOutOfRangeException(nameof(amount), "Negatif tutarlar desteklenmiyor.");
        amount = Math.Round(amount, 2, MidpointRounding.AwayFromZero);
        if (amount > MaxAmount)
            throw new ArgumentOutOfRangeException(nameof(amount), "Tutar çok büyük.");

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
    /// Türkçe biçimde ("1.250,50") ya da ondalık noktayla ("1250.50") yazılmış bir
    /// tutarı ayrıştırır. Ardından tam üç rakam gelen nokta binlik ayırıcı sayılır,
    /// yani "1.500" bin beş yüzdür.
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
