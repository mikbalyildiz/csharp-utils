namespace CSharp.Validation.Turkey;

/// <summary>
/// Turkish national identification number (T.C. Kimlik No).
/// </summary>
/// <remarks>
/// An 11 digit number whose first digit is not 0. Digit 10 and digit 11 are
/// check digits:
/// <list type="bullet">
///   <item>d10 = ((d1 + d3 + d5 + d7 + d9) × 7 − (d2 + d4 + d6 + d8)) mod 10</item>
///   <item>d11 = (d1 + d2 + … + d10) mod 10</item>
/// </list>
/// Passing this check only means the number is well formed; it does not
/// mean a person with that number exists.
/// </remarks>
public static class TcKimlik
{
    /// <summary>True when <paramref name="value"/> is a well formed T.C. Kimlik No.</summary>
    public static bool IsValid(string? value)
    {
        if (value is null || value.Length != 11 || value[0] == '0' || !value.All(char.IsAsciiDigit))
            return false;

        var d = value.Select(c => c - '0').ToArray();
        return d[9] == TenthDigit(d) && d[10] == EleventhDigit(d);
    }

    /// <summary>
    /// Generates a random, well formed number for test data and seeding.
    /// Never use it to stand in for a real person's identity.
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
        // The intermediate value can be negative; keep the result in 0..9.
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
