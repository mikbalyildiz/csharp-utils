using System.Globalization;
using System.Text;

namespace CSharp.Extensions;

/// <summary>Extension methods for <see cref="string"/>.</summary>
public static class StringExtensions
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    /// <summary>True when the string is null, empty or only whitespace.</summary>
    public static bool IsNullOrBlank(this string? value) => string.IsNullOrWhiteSpace(value);

    /// <summary>
    /// Shortens the string to at most <paramref name="maxLength"/> characters,
    /// ending with <paramref name="ellipsis"/> when something was cut.
    /// </summary>
    /// <example><c>"Merhaba dünya".Truncate(8)</c> returns <c>"Merhaba…"</c>.</example>
    public static string Truncate(this string value, int maxLength, string ellipsis = "…")
    {
        ArgumentNullException.ThrowIfNull(value);
        ArgumentOutOfRangeException.ThrowIfNegative(maxLength);

        if (value.Length <= maxLength)
            return value;
        if (maxLength <= ellipsis.Length)
            return value[..maxLength];
        return value[..(maxLength - ellipsis.Length)].TrimEnd() + ellipsis;
    }

    /// <summary>
    /// Converts text to a URL slug: lower case ASCII letters and digits joined
    /// with hyphens. Turkish letters are folded (ş → s, ı → i).
    /// </summary>
    /// <example><c>"Çok Güzel Şeyler!".ToSlug()</c> returns <c>"cok-guzel-seyler"</c>.</example>
    public static string ToSlug(this string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        var folded = value.RemoveDiacritics().ToLowerInvariant();
        var builder = new StringBuilder(folded.Length);
        var pendingDash = false;

        foreach (var c in folded)
        {
            if (c is (>= 'a' and <= 'z') or (>= '0' and <= '9'))
            {
                if (pendingDash && builder.Length > 0)
                    builder.Append('-');
                builder.Append(c);
                pendingDash = false;
            }
            else
            {
                pendingDash = true;
            }
        }
        return builder.ToString();
    }

    /// <summary>
    /// Title-cases each word using Turkish casing rules, so "istanbul" becomes
    /// "İstanbul" and "IŞIK" becomes "Işık".
    /// </summary>
    public static string ToTitleCaseTr(this string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return Turkish.TextInfo.ToTitleCase(value.ToLower(Turkish));
    }

    /// <summary>
    /// Removes accents and maps Turkish-specific letters to ASCII
    /// (ç, ğ, ı, İ, ö, ş, ü and their capitals).
    /// </summary>
    public static string RemoveDiacritics(this string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        // ı and İ do not decompose, so map them before normalising.
        var mapped = value.Replace('ı', 'i').Replace('İ', 'I');
        var decomposed = mapped.Normalize(NormalizationForm.FormD);

        var builder = new StringBuilder(decomposed.Length);
        foreach (var c in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                builder.Append(c);
        }
        return builder.ToString().Normalize(NormalizationForm.FormC);
    }

    /// <summary>Converts "user first name" or "user_first_name" to "userFirstName".</summary>
    public static string ToCamelCase(this string value)
    {
        var words = SplitWords(value);
        if (words.Count == 0)
            return string.Empty;

        var builder = new StringBuilder(words[0].ToLowerInvariant());
        foreach (var word in words.Skip(1))
            builder.Append(char.ToUpperInvariant(word[0])).Append(word[1..].ToLowerInvariant());
        return builder.ToString();
    }

    /// <summary>Converts "UserFirstName" or "user first name" to "user_first_name".</summary>
    public static string ToSnakeCase(this string value) =>
        string.Join('_', SplitWords(value).Select(w => w.ToLowerInvariant()));

    /// <summary>Converts "UserFirstName" or "user first name" to "user-first-name".</summary>
    public static string ToKebabCase(this string value) =>
        string.Join('-', SplitWords(value).Select(w => w.ToLowerInvariant()));

    /// <summary>The first <paramref name="length"/> characters, or the whole string if shorter.</summary>
    public static string Left(this string value, int length)
    {
        ArgumentNullException.ThrowIfNull(value);
        ArgumentOutOfRangeException.ThrowIfNegative(length);
        return value.Length <= length ? value : value[..length];
    }

    /// <summary>The last <paramref name="length"/> characters, or the whole string if shorter.</summary>
    public static string Right(this string value, int length)
    {
        ArgumentNullException.ThrowIfNull(value);
        ArgumentOutOfRangeException.ThrowIfNegative(length);
        return value.Length <= length ? value : value[^length..];
    }

    /// <summary>Reverses the string, keeping surrogate pairs and combined characters intact.</summary>
    public static string Reverse(this string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        var elements = new List<string>();
        var enumerator = StringInfo.GetTextElementEnumerator(value);
        while (enumerator.MoveNext())
            elements.Add(enumerator.GetTextElement());

        elements.Reverse();
        return string.Concat(elements);
    }

    /// <summary>Counts non-overlapping occurrences of <paramref name="needle"/>.</summary>
    public static int CountOccurrences(this string value, string needle,
        StringComparison comparison = StringComparison.Ordinal)
    {
        ArgumentNullException.ThrowIfNull(value);
        ArgumentException.ThrowIfNullOrEmpty(needle);

        var count = 0;
        for (var i = value.IndexOf(needle, comparison); i >= 0; i = value.IndexOf(needle, i + needle.Length, comparison))
            count++;
        return count;
    }

    /// <summary>
    /// Hides the middle of a string, keeping <paramref name="visibleStart"/> and
    /// <paramref name="visibleEnd"/> characters. Handy for card numbers and e-mails in logs.
    /// </summary>
    /// <example><c>"5355123456".Mask(3, 2)</c> returns <c>"535*****56"</c>.</example>
    public static string Mask(this string value, int visibleStart = 0, int visibleEnd = 4, char maskChar = '*')
    {
        ArgumentNullException.ThrowIfNull(value);

        if (visibleStart + visibleEnd >= value.Length)
            return value;
        var hidden = value.Length - visibleStart - visibleEnd;
        return value[..visibleStart] + new string(maskChar, hidden) + value[^visibleEnd..];
    }

    /// <summary>Ordinal, case-insensitive equality that treats two nulls as equal.</summary>
    public static bool EqualsIgnoreCase(this string? value, string? other) =>
        string.Equals(value, other, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Splits identifiers and phrases into words: on spaces, underscores and
    /// hyphens, and before an upper-case letter that follows a lower-case one.
    /// </summary>
    private static List<string> SplitWords(string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        var words = new List<string>();
        var current = new StringBuilder();

        for (var i = 0; i < value.Length; i++)
        {
            var c = value[i];
            if (!char.IsLetterOrDigit(c))
            {
                Flush();
                continue;
            }
            if (char.IsUpper(c) && current.Length > 0 && char.IsLower(value[i - 1]))
                Flush();
            current.Append(c);
        }
        Flush();
        return words;

        void Flush()
        {
            if (current.Length > 0)
                words.Add(current.ToString());
            current.Clear();
        }
    }
}
