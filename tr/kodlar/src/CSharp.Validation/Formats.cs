using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace CSharp.Validation;

/// <summary>E-posta adresleri.</summary>
public static partial class Email
{
    // Bilerek pratik tutuldu: tek bir "@", en az iki harfli bir üst alan adı
    // olan noktalı bir alan adı, boşluk yok. RFC 5322'nin tamamı, pratikte hiçbir
    // posta sunucusunun teslim etmediği adresleri de kabul eder.
    [GeneratedRegex(@"^[A-Za-z0-9._%+\-]+@(?:[A-Za-z0-9](?:[A-Za-z0-9\-]{0,61}[A-Za-z0-9])?\.)+[A-Za-z]{2,}$")]
    private static partial Regex Pattern();

    /// <summary><c>ad.soyad@ornek.com.tr</c> gibi makul bir e-posta adresi için true.</summary>
    public static bool IsValid(string? value) =>
        value is { Length: <= 254 } && !value.Contains("..") && Pattern().IsMatch(value);
}

/// <summary>Web adresleri.</summary>
public static class Url
{
    /// <summary>Host içeren mutlak bir http ya da https URL'si için true.</summary>
    public static bool IsValid(string? value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
        && !string.IsNullOrEmpty(uri.Host);
}

/// <summary>IP adresleri.</summary>
public static class IpAddress
{
    /// <summary>
    /// Noktalı dört parçalı bir IPv4 adresi için true.
    /// "1" ya da "010.1.1.1" gibi biçimleri de kabul eden
    /// <see cref="IPAddress.TryParse(string, out IPAddress)"/> metodundan daha katıdır.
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

    /// <summary>"::1" gibi kısaltılmış biçimler dahil her IPv6 adresi için true.</summary>
    public static bool IsV6(string? value) =>
        value is not null && value.Contains(':')
        && IPAddress.TryParse(value, out var address)
        && address.AddressFamily == AddressFamily.InterNetworkV6;
}

/// <summary>Donanım (MAC) adresleri.</summary>
public static partial class MacAddress
{
    [GeneratedRegex(@"^[0-9A-Fa-f]{2}([:-])(?:[0-9A-Fa-f]{2}\1){4}[0-9A-Fa-f]{2}$")]
    private static partial Regex Pattern();

    /// <summary>Tutarlı biçimde ':' ya da '-' ile ayrılmış altı hex çift için true.</summary>
    public static bool IsValid(string? value) => value is not null && Pattern().IsMatch(value);
}

/// <summary>CSS tarzı hex renkler.</summary>
public static partial class HexColor
{
    [GeneratedRegex("^#(?:[0-9A-Fa-f]{3}|[0-9A-Fa-f]{4}|[0-9A-Fa-f]{6}|[0-9A-Fa-f]{8})$")]
    private static partial Regex Pattern();

    /// <summary>#RGB, #RGBA, #RRGGBB ya da #RRGGBBAA için true.</summary>
    public static bool IsValid(string? value) => value is not null && Pattern().IsMatch(value);
}

/// <summary>Base64 metin.</summary>
public static class Base64
{
    /// <summary><paramref name="value"/> standart Base64 olarak çözülebiliyorsa true.</summary>
    public static bool IsValid(string? value)
    {
        if (string.IsNullOrEmpty(value) || value.Length % 4 != 0)
            return false;
        var buffer = new byte[value.Length * 3 / 4];
        return Convert.TryFromBase64String(value, buffer, out _);
    }
}

/// <summary>JSON belgeleri.</summary>
public static class Json
{
    /// <summary><paramref name="value"/> tek ve düzgün biçimli bir JSON değeriyse true.</summary>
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

/// <summary>Metin olarak yazılmış tarihler.</summary>
public static class DateText
{
    private static readonly string[] TurkishFormats = { "dd.MM.yyyy", "d.M.yyyy" };

    /// <summary>
    /// Türkçe biçimde yazılmış gerçek bir takvim tarihi için true: "01.12.2026" ya da
    /// "1.12.2026". "30.02.2026" gibi olanaksız tarihleri reddeder.
    /// </summary>
    public static bool IsValidTr(string? value) =>
        DateTime.TryParseExact(value, TurkishFormats, CultureInfo.InvariantCulture,
            DateTimeStyles.None, out _);
}
