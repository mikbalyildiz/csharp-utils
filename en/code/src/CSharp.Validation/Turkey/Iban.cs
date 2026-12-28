using System.Text;

namespace CSharp.Validation.Turkey;

/// <summary>International Bank Account Number checks, with helpers for Turkish IBANs.</summary>
public static class Iban
{
    private const int TurkishLength = 26;

    /// <summary>
    /// True when <paramref name="value"/> passes the ISO 13616 mod-97 check.
    /// Spaces are ignored and letters may be lower case.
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
    /// True for a valid Turkish IBAN: "TR", two check digits, five digit bank
    /// code, a reserved "0" and a 16 digit account number (26 characters).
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
    /// Writes the IBAN in groups of four, the way banks print it:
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

    // Letters become two digits (A = 10 … Z = 35). The number is far too long
    // for any integer type, so the remainder is computed piece by piece.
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
