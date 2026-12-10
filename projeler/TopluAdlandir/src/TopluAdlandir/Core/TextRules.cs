using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace TopluAdlandir.Core;

/// <summary>
/// Pure string transformations. Nothing here touches the file system,
/// which keeps every rule easy to reason about and to test.
/// </summary>
public static class TextRules
{
    private static readonly Regex TokenPattern = new(@"\{(ad|ext|n|tarih)(?::([^}]*))?\}", RegexOptions.Compiled);

    public static string FindReplace(string input, string find, string replace, bool useRegex)
    {
        if (string.IsNullOrEmpty(find))
        {
            return input;
        }

        // In regex mode the replacement may refer to groups as $1 or ${name}.
        return useRegex
            ? Regex.Replace(input, find, replace)
            : input.Replace(find, replace, StringComparison.Ordinal);
    }

    /// <summary>
    /// Expands {ad}, {ext}, {n[:format]} and {tarih[:format]} in the template.
    /// Unknown tokens are left untouched so a typo is visible in the preview.
    /// </summary>
    public static string ApplyTemplate(string template, string stem, string extension, int counter, DateTime fileDate)
    {
        return TokenPattern.Replace(template, match =>
        {
            string format = match.Groups[2].Success ? match.Groups[2].Value : string.Empty;
            return match.Groups[1].Value switch
            {
                "ad" => stem,
                "ext" => extension,
                "n" => counter.ToString(format.Length > 0 ? format : "0", CultureInfo.InvariantCulture),
                "tarih" => fileDate.ToString(format.Length > 0 ? format : "yyyy-MM-dd", CultureInfo.InvariantCulture),
                _ => match.Value
            };
        });
    }

    /// <summary>
    /// Lower-cases using Turkish rules (I -> ı, İ -> i). The dotted/dotless pairs are
    /// handled explicitly so the result does not depend on ICU being available.
    /// </summary>
    public static string ToTurkishLower(string input)
    {
        var builder = new StringBuilder(input.Length);
        foreach (char c in input)
        {
            builder.Append(c switch
            {
                'I' => 'ı',
                'İ' => 'i',
                _ => char.ToLowerInvariant(c)
            });
        }
        return builder.ToString();
    }

    /// <summary>Upper-cases using Turkish rules (i -> İ, ı -> I).</summary>
    public static string ToTurkishUpper(string input)
    {
        var builder = new StringBuilder(input.Length);
        foreach (char c in input)
        {
            builder.Append(c switch
            {
                'i' => 'İ',
                'ı' => 'I',
                _ => char.ToUpperInvariant(c)
            });
        }
        return builder.ToString();
    }

    /// <summary>
    /// Replaces Turkish letters with their closest ASCII counterparts and turns
    /// whitespace into dashes, which gives names that travel well between systems.
    /// </summary>
    public static string CleanTurkish(string input)
    {
        var builder = new StringBuilder(input.Length);
        foreach (char c in input)
        {
            builder.Append(c switch
            {
                'ç' => "c", 'Ç' => "C",
                'ğ' => "g", 'Ğ' => "G",
                'ı' => "i", 'İ' => "I",
                'ö' => "o", 'Ö' => "O",
                'ş' => "s", 'Ş' => "S",
                'ü' => "u", 'Ü' => "U",
                _ when char.IsWhiteSpace(c) => "-",
                _ => c.ToString()
            });
        }
        return builder.ToString();
    }
}
