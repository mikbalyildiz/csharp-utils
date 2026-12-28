namespace CSharp.Validation.Turkey;

/// <summary>Türkiye posta kodları.</summary>
public static class PostalCode
{
    /// <summary>
    /// İlk iki hanesi geçerli bir il plaka kodu (01–81) olan beş haneli bir kod
    /// için true; örneğin Erzurum için "25240".
    /// </summary>
    public static bool IsValidTr(string? value)
    {
        if (value is null || value.Length != 5 || !value.All(char.IsAsciiDigit))
            return false;

        var province = (value[0] - '0') * 10 + (value[1] - '0');
        return province is >= 1 and <= 81;
    }
}
