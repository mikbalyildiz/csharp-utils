namespace CSharp.Validation.Turkey;

/// <summary>Şirketler için Vergi Kimlik Numarası (VKN).</summary>
/// <remarks>
/// On hanelidir; sonuncusu, ilk dokuz haneden Gelir İdaresi Başkanlığı'nın
/// (GİB) yayımladığı algoritmayla hesaplanan kontrol hanesidir.
/// </remarks>
public static class Vkn
{
    /// <summary><paramref name="value"/> doğru biçimli 10 haneli bir VKN ise true.</summary>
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
