using System.Text.RegularExpressions;

namespace CSharp.Validation.Turkey;

/// <summary>Türkiye araç plakaları.</summary>
/// <remarks>
/// Plaka bir il kodu (01–81), bir ile üç harf ve iki ile beş rakamdan oluşur;
/// şu biçimlerden birindedir: <c>99 A 9999</c>, <c>99 A 99999</c>,
/// <c>99 AB 999</c>, <c>99 AB 9999</c>, <c>99 ABC 99</c>, <c>99 ABC 999</c>.
/// Harflerde Türkçeye özgü Ç, Ğ, İ, Ö, Ş ve Ü kullanılmaz.
/// </remarks>
public static partial class Plate
{
    [GeneratedRegex(@"^(?<city>\d{2})(?<letters>[A-Z]{1,3})(?<digits>\d{2,5})$")]
    private static partial Regex Pattern();

    /// <summary><paramref name="value"/> geçerli bir plakaysa true. Boşluklar ve harf büyüklüğü yok sayılır.</summary>
    public static bool IsValid(string? value)
    {
        if (value is null)
            return false;

        var match = Pattern().Match(value.Replace(" ", string.Empty).ToUpperInvariant());
        if (!match.Success)
            return false;

        var city = int.Parse(match.Groups["city"].Value);
        if (city is < 1 or > 81)
            return false;

        var letters = match.Groups["letters"].Length;
        var digits = match.Groups["digits"].Length;
        return (letters, digits) switch
        {
            (1, 4 or 5) => true,
            (2, 3 or 4) => true,
            (3, 2 or 3) => true,
            _ => false,
        };
    }

    /// <summary>Geçerli bir plakanın ili; örneğin "25 ABC 123" için "Erzurum".</summary>
    public static string? CityOf(string? value) =>
        IsValid(value) ? City.FromPlateCode(int.Parse(value!.Trim()[..2])) : null;
}
