using System.Text.RegularExpressions;

namespace CSharp.Validation.Turkey;

/// <summary>Turkish vehicle registration plates.</summary>
/// <remarks>
/// A plate is a province code (01–81), one to three letters and two to five
/// digits, in one of these shapes: <c>99 A 9999</c>, <c>99 A 99999</c>,
/// <c>99 AB 999</c>, <c>99 AB 9999</c>, <c>99 ABC 99</c>, <c>99 ABC 999</c>.
/// Letters exclude the Turkish-only characters Ç, Ğ, İ, Ö, Ş and Ü.
/// </remarks>
public static partial class Plate
{
    [GeneratedRegex(@"^(?<city>\d{2})(?<letters>[A-Z]{1,3})(?<digits>\d{2,5})$")]
    private static partial Regex Pattern();

    /// <summary>True when <paramref name="value"/> is a valid plate. Spaces and case are ignored.</summary>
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

    /// <summary>The province name for a valid plate, for example "Erzurum" for "25 ABC 123".</summary>
    public static string? CityOf(string? value) =>
        IsValid(value) ? City.FromPlateCode(int.Parse(value!.Trim()[..2])) : null;
}
