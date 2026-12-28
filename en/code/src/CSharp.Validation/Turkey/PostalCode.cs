namespace CSharp.Validation.Turkey;

/// <summary>Turkish postal codes.</summary>
public static class PostalCode
{
    /// <summary>
    /// True for a five digit code whose first two digits are a valid
    /// province plate code (01–81), for example "25240" for Erzurum.
    /// </summary>
    public static bool IsValidTr(string? value)
    {
        if (value is null || value.Length != 5 || !value.All(char.IsAsciiDigit))
            return false;

        var province = (value[0] - '0') * 10 + (value[1] - '0');
        return province is >= 1 and <= 81;
    }
}
