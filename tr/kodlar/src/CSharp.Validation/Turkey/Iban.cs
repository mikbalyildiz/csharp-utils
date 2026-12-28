using System.Text;

namespace CSharp.Validation.Turkey;

/// <summary>Uluslararası Banka Hesap Numarası (IBAN) kontrolleri ve Türk IBAN'ları için yardımcılar.</summary>
public static class Iban
{
    private const int TurkishLength = 26;

    /// <summary>
    /// <paramref name="value"/> ISO 13616 mod-97 kontrolünden geçerse true.
    /// Boşluklar yok sayılır, harfler küçük olabilir.
    /// </summary>
    public static bool IsValid(string? value)
    {
        var iban = Compact(value);
        if (iban.Length is < 15 or > 34)
            return false;
        if (!char.IsAsciiLetterUpper(iban[0]) || !char.IsAsciiLetterUpper(iban[1]) ||
            !char.IsAsciiDigit(iban[2]) || !char.IsAsciiDigit(iban[3]))
            return false;
        if (!iban.All(char.IsAsciiLetterOrDigit))
            return false;

        return Mod97(iban[4..] + iban[..4]) == 1;
    }

    /// <summary>
    /// Geçerli bir Türk IBAN'ı için true: "TR", iki kontrol hanesi, beş haneli banka
    /// kodu, ayrılmış bir "0" ve 16 haneli hesap numarası (26 karakter).
    /// </summary>
    public static bool IsValidTr(string? value)
    {
        var iban = Compact(value);
        return iban.Length == TurkishLength
               && iban.StartsWith("TR", StringComparison.Ordinal)
               && iban[2..].All(char.IsAsciiDigit)
               && IsValid(iban);
    }

    /// <summary>
    /// IBAN'ı bankaların yazdığı gibi dörderli gruplar halinde yazar:
    /// "TR33 0006 1005 1978 6457 8413 26".
    /// </summary>
    public static string Format(string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        var iban = Compact(value);
        var builder = new StringBuilder(iban.Length + iban.Length / 4);
        for (var i = 0; i < iban.Length; i++)
        {
            if (i > 0 && i % 4 == 0)
                builder.Append(' ');
            builder.Append(iban[i]);
        }
        return builder.ToString();
    }

    private static string Compact(string? value) =>
        value is null ? string.Empty : value.Replace(" ", string.Empty).ToUpperInvariant();

    // Harfler iki haneli sayıya dönüşür (A = 10 … Z = 35). Sayı hiçbir tamsayı
    // tipine sığmayacak kadar uzun olduğundan kalan parça parça hesaplanır.
    private static int Mod97(string text)
    {
        var remainder = 0;
        foreach (var c in text)
        {
            var value = char.IsAsciiDigit(c) ? c - '0' : c - 'A' + 10;
            remainder = value < 10
                ? (remainder * 10 + value) % 97
                : (remainder * 100 + value) % 97;
        }
        return remainder;
    }
}
