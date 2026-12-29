using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace CSharp.Validation;

/// <summary>E-mail addresses.</summary>
public static partial class Email
{
    // Deliberately pragmatic: one "@", a dot-separated domain with a TLD of
    // at least two letters, no spaces. Full RFC 5322 accepts addresses no
    // mail server in practice delivers to.
    [GeneratedRegex(@"^[A-Za-z0-9._%+\-]+@(?:[A-Za-z0-9](?:[A-Za-z0-9\-]{0,61}[A-Za-z0-9])?\.)+[A-Za-z]{2,}$")]
    private static partial Regex Pattern();

    /// <summary>True for a plausible e-mail address such as <c>ad.soyad@ornek.com.tr</c>.</summary>
    public static bool IsValid(string? value) =>
        value is { Length: <= 254 } && !value.Contains("..") && Pattern().IsMatch(value);
}

/// <summary>Web addresses.</summary>
public static class Url
{
    /// <summary>True for an absolute http or https URL with a host.</summary>
    public static bool IsValid(string? value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
        && !string.IsNullOrEmpty(uri.Host);
}

/// <summary>IP addresses.</summary>
public static class IpAddress
{
    /// <summary>
    /// True for a dotted-quad IPv4 address. Stricter than
    /// <see cref="IPAddress.TryParse(string, out IPAddress)"/>, which also
    /// accepts forms like "1" or "010.1.1.1".
    /// </summary>
    public static bool IsV4(string? value)
    {
        var parts = value?.Split('.');
        if (parts is not { Length: 4 })
            return false;

        return parts.All(p =>
            p.Length is >= 1 and <= 3
            && p.All(char.IsAsciiDigit)
            && (p.Length == 1 || p[0] != '0')
            && int.Parse(p, CultureInfo.InvariantCulture) <= 255);
    }

    /// <summary>True for any IPv6 address, including compressed forms like "::1".</summary>
    public static bool IsV6(string? value) =>
        value is not null && value.Contains(':')
        && IPAddress.TryParse(value, out var address)
        && address.AddressFamily == AddressFamily.InterNetworkV6;
}

/// <summary>Hardware (MAC) addresses.</summary>
public static partial class MacAddress
{
    [GeneratedRegex(@"^[0-9A-Fa-f]{2}([:-])(?:[0-9A-Fa-f]{2}\1){4}[0-9A-Fa-f]{2}$")]
    private static partial Regex Pattern();

    /// <summary>True for six hex pairs separated consistently by ':' or '-'.</summary>
    public static bool IsValid(string? value) => value is not null && Pattern().IsMatch(value);
}

/// <summary>CSS-style hex colours.</summary>
public static partial class HexColor
{
    [GeneratedRegex("^#(?:[0-9A-Fa-f]{3}|[0-9A-Fa-f]{4}|[0-9A-Fa-f]{6}|[0-9A-Fa-f]{8})$")]
    private static partial Regex Pattern();

    /// <summary>True for #RGB, #RGBA, #RRGGBB or #RRGGBBAA.</summary>
    public static bool IsValid(string? value) => value is not null && Pattern().IsMatch(value);
}

/// <summary>Base64 text.</summary>
public static class Base64
{
    /// <summary>True when <paramref name="value"/> decodes as standard Base64.</summary>
    public static bool IsValid(string? value)
    {
        if (string.IsNullOrEmpty(value) || value.Length % 4 != 0)
            return false;
        var buffer = new byte[value.Length * 3 / 4];
        return Convert.TryFromBase64String(value, buffer, out _);
    }
}

/// <summary>JSON documents.</summary>
public static class Json
{
    /// <summary>True when <paramref name="value"/> is a single well formed JSON value.</summary>
    public static bool IsWellFormed(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return false;
        try
        {
            using var _ = JsonDocument.Parse(value);
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }
}

/// <summary>Dates written as text.</summary>
public static class DateText
{
    private static readonly string[] TurkishFormats = { "dd.MM.yyyy", "d.M.yyyy" };

    /// <summary>
    /// True for a real calendar date written the Turkish way, "01.12.2026" or
    /// "1.12.2026". Rejects impossible dates such as "30.02.2026".
    /// </summary>
    public static bool IsValidTr(string? value) =>
        DateTime.TryParseExact(value, TurkishFormats, CultureInfo.InvariantCulture,
            DateTimeStyles.None, out _);
}
