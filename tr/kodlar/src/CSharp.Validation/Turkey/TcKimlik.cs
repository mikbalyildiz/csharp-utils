namespace CSharp.Validation.Turkey;

/// <summary>
/// T.C. Kimlik Numarası.
/// </summary>
/// <remarks>
/// İlk hanesi 0 olmayan 11 haneli bir sayıdır. 10. ve 11. haneler kontrol
/// haneleridir:
/// <list type="bullet">
///   <item>d10 = ((d1 + d3 + d5 + d7 + d9) × 7 − (d2 + d4 + d6 + d8)) mod 10</item>
///   <item>d11 = (d1 + d2 + … + d10) mod 10</item>
/// </list>
/// Bu kontrolden geçmek yalnızca numaranın doğru biçimli olduğunu gösterir;
/// o numaraya sahip bir kişinin var olduğu anlamına gelmez.
/// </remarks>
public static class TcKimlik
{
    /// <summary><paramref name="value"/> doğru biçimli bir T.C. Kimlik No ise true.</summary>
    public static bool IsValid(string? value)
    {
        if (value is null || value.Length != 11 || value[0] == '0' || !value.All(char.IsAsciiDigit))
            return false;

        var d = value.Select(c => c - '0').ToArray();
        return d[9] == TenthDigit(d) && d[10] == EleventhDigit(d);
    }

    /// <summary>
    /// Test verisi ve örnek veri için rastgele, doğru biçimli bir numara üretir.
    /// Asla gerçek bir kişinin kimliği yerine kullanmayın.
    /// </summary>
    public static string GenerateForTest(Random? random = null)
    {
        random ??= Random.Shared;

        var d = new int[11];
        d[0] = random.Next(1, 10);
        for (var i = 1; i < 9; i++)
            d[i] = random.Next(10);
        d[9] = TenthDigit(d);
        d[10] = EleventhDigit(d);
        return string.Concat(d);
    }

    private static int TenthDigit(IReadOnlyList<int> d)
    {
        var odd = d[0] + d[2] + d[4] + d[6] + d[8];
        var even = d[1] + d[3] + d[5] + d[7];
        // Ara değer negatif olabilir; sonucu 0..9 aralığında tut.
        return ((odd * 7 - even) % 10 + 10) % 10;
    }

    private static int EleventhDigit(IReadOnlyList<int> d)
    {
        var sum = 0;
        for (var i = 0; i < 10; i++)
            sum += d[i];
        return sum % 10;
    }
}
