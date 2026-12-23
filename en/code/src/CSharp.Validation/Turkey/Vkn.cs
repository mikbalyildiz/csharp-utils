namespace CSharp.Validation.Turkey;

/// <summary>Turkish tax identification number for companies (Vergi Kimlik No, VKN).</summary>
/// <remarks>
/// Ten digits; the last one is a check digit computed from the first nine by
/// the algorithm published by the Revenue Administration (GİB).
/// </remarks>
public static class Vkn
{
    /// <summary>True when <paramref name="value"/> is a well formed 10 digit VKN.</summary>
    public static bool IsValid(string? value)
    {
        if (value is null || value.Length != 10 || !value.All(char.IsAsciiDigit))
            return false;

        var sum = 0;
        for (var i = 0; i < 9; i++)
        {
            var digit = value[i] - '0';
            var shifted = (digit + 9 - i) % 10;
            var weighted = shifted * (1 << (9 - i)) % 9;
            if (shifted != 0 && weighted == 0)
                weighted = 9;
            sum += weighted;
        }

        var check = (10 - sum % 10) % 10;
        return check == value[9] - '0';
    }
}
