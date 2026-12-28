namespace CSharp.Validation.Turkey;

/// <summary>Turkish phone numbers.</summary>
public static class Phone
{
    /// <summary>
    /// Converts the usual ways of writing a Turkish number into E.164
    /// (<c>+905321234567</c>). Accepts "0532 123 45 67", "+90 (532) 123-4567",
    /// "905321234567" and "5321234567". Returns null when the input is not a
    /// plausible Turkish number.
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

    /// <summary>True for a landline, mobile or 850 number in any common notation.</summary>
    public static bool IsValidTr(string? value) => NormalizeTr(value) is not null;

    /// <summary>True for a mobile number (national number starting with 5).</summary>
    public static bool IsMobileTr(string? value) => NormalizeTr(value)?[3] == '5';

    // Geographic area codes start with 2, 3 or 4; mobile numbers with 5;
    // 850 is the nationwide non-geographic range.
    private static bool IsKnownPrefix(string national) =>
        national[0] is '2' or '3' or '4' or '5' || national.StartsWith("850", StringComparison.Ordinal);
}
