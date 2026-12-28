namespace CSharp.Validation.Turkey;

/// <summary>Türkiye telefon numaraları.</summary>
public static class Phone
{
    /// <summary>
    /// Türk numaralarının yaygın yazılışlarını E.164 biçimine çevirir
    /// (<c>+905321234567</c>). "0532 123 45 67", "+90 (532) 123-4567",
    /// "905321234567" ve "5321234567" kabul edilir. Girdi makul bir Türk
    /// numarası değilse null döner.
    /// </summary>
    public static string? NormalizeTr(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        var digits = new string(value.Where(char.IsAsciiDigit).ToArray());
        if (digits.StartsWith("90", StringComparison.Ordinal) && digits.Length == 12)
            digits = digits[2..];
        else if (digits.StartsWith('0') && digits.Length == 11)
            digits = digits[1..];

        if (digits.Length != 10 || !IsKnownPrefix(digits))
            return null;
        return "+90" + digits;
    }

    /// <summary>Yaygın yazılışlardan herhangi biriyle sabit hat, cep ya da 850 numarası için true.</summary>
    public static bool IsValidTr(string? value) => NormalizeTr(value) is not null;

    /// <summary>Cep telefonu numarası için true (ulusal numara 5 ile başlar).</summary>
    public static bool IsMobileTr(string? value) => NormalizeTr(value)?[3] == '5';

    // Coğrafi alan kodları 2, 3 ya da 4 ile, cep numaraları 5 ile başlar;
    // 850 ülke çapında coğrafi olmayan aralıktır.
    private static bool IsKnownPrefix(string national) =>
        national[0] is '2' or '3' or '4' or '5' || national.StartsWith("850", StringComparison.Ordinal);
}
