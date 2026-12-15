using System.Globalization;
using System.Text;

namespace CSharp.Extensions;

/// <summary><see cref="string"/> için extension metotlar.</summary>
public static class StringExtensions
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    /// <summary>Dizgi null, boş ya da yalnızca boşluksa true.</summary>
    public static bool IsNullOrBlank(this string? value) => string.IsNullOrWhiteSpace(value);

    /// <summary>
    /// Dizgiyi en fazla <paramref name="maxLength"/> karaktere kısaltır;
    /// bir şey kesildiyse sonuna <paramref name="ellipsis"/> koyar.
    /// </summary>
    /// <example><c>"Merhaba dünya".Truncate(8)</c> sonucu <c>"Merhaba…"</c> olur.</example>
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
    /// Metni URL slug'ına çevirir: tirelerle birleştirilmiş küçük ASCII harfler
    /// ve rakamlar. Türkçe harfler sadeleştirilir (ş → s, ı → i).
    /// </summary>
    /// <example><c>"Çok Güzel Şeyler!".ToSlug()</c> sonucu <c>"cok-guzel-seyler"</c> olur.</example>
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
    /// Türkçe büyük/küçük harf kurallarıyla her kelimenin ilk harfini büyütür;
    /// "istanbul" "İstanbul", "IŞIK" ise "Işık" olur.
    /// </summary>
    public static string ToTitleCaseTr(this string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return Turkish.TextInfo.ToTitleCase(value.ToLower(Turkish));
    }

    /// <summary>
    /// Aksanları kaldırır ve Türkçeye özgü harfleri ASCII'ye eşler
    /// (ç, ğ, ı, İ, ö, ş, ü ve büyükleri).
    /// </summary>
    public static string RemoveDiacritics(this string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        // ı ve İ ayrıştırılamaz, bu yüzden normalleştirmeden önce eşlenir.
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

    /// <summary>"user first name" ya da "user_first_name" ifadesini "userFirstName" yapar.</summary>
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

    /// <summary>"UserFirstName" ya da "user first name" ifadesini "user_first_name" yapar.</summary>
    public static string ToSnakeCase(this string value) =>
        string.Join('_', SplitWords(value).Select(w => w.ToLowerInvariant()));

    /// <summary>"UserFirstName" ya da "user first name" ifadesini "user-first-name" yapar.</summary>
    public static string ToKebabCase(this string value) =>
        string.Join('-', SplitWords(value).Select(w => w.ToLowerInvariant()));

    /// <summary>İlk <paramref name="length"/> karakter; dizgi daha kısaysa tamamı.</summary>
    public static string Left(this string value, int length)
    {
        ArgumentNullException.ThrowIfNull(value);
        ArgumentOutOfRangeException.ThrowIfNegative(length);
        return value.Length <= length ? value : value[..length];
    }

    /// <summary>Son <paramref name="length"/> karakter; dizgi daha kısaysa tamamı.</summary>
    public static string Right(this string value, int length)
    {
        ArgumentNullException.ThrowIfNull(value);
        ArgumentOutOfRangeException.ThrowIfNegative(length);
        return value.Length <= length ? value : value[^length..];
    }

    /// <summary>Dizgiyi ters çevirir; surrogate çiftleri ve birleşik karakterler bozulmaz.</summary>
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

    /// <summary><paramref name="needle"/> ifadesinin çakışmadan kaç kez geçtiğini sayar.</summary>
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
    /// Dizginin ortasını gizler; baştan <paramref name="visibleStart"/>, sondan
    /// <paramref name="visibleEnd"/> karakter görünür kalır. Loglardaki kart numaraları ve e-postalar için kullanışlıdır.
    /// </summary>
    /// <example><c>"5355123456".Mask(3, 2)</c> sonucu <c>"535*****56"</c> olur.</example>
    public static string Mask(this string value, int visibleStart = 0, int visibleEnd = 4, char maskChar = '*')
    {
        ArgumentNullException.ThrowIfNull(value);

        if (visibleStart + visibleEnd >= value.Length)
            return value;
        var hidden = value.Length - visibleStart - visibleEnd;
        return value[..visibleStart] + new string(maskChar, hidden) + value[^visibleEnd..];
    }

    /// <summary>Ordinal, büyük/küçük harf duyarsız eşitlik; iki null değeri eşit sayar.</summary>
    public static bool EqualsIgnoreCase(this string? value, string? other) =>
        string.Equals(value, other, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Tanımlayıcıları ve ifadeleri kelimelere böler: boşluk, alt çizgi ve
    /// tirede, ayrıca küçük harften sonra gelen büyük harfin önünde.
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
