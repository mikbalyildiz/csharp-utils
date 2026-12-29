namespace CSharp.Validation;

/// <summary>Bir parolanın ne kadar güçlü olduğu, 0'dan (kullanılamaz) 4'e (güçlü) kadar.</summary>
public enum PasswordStrength
{
    /// <summary>En kısa uzunluk şartını sağlamıyor.</summary>
    VeryWeak,
    /// <summary>Yeterince uzun ama tek tür karakter içeriyor.</summary>
    Weak,
    /// <summary>İki tür karakter.</summary>
    Fair,
    /// <summary>Üç tür karakter.</summary>
    Good,
    /// <summary>Dört türün hepsi ve en az 12 karakter.</summary>
    Strong,
}

/// <summary><see cref="Password.Check"/> sonucu.</summary>
/// <param name="Strength">Genel değerlendirme.</param>
/// <param name="Problems">Düzeltilmesi gerekenler; sade Türkçe, kullanıcıya gösterilmeye hazır.</param>
public sealed record PasswordReport(PasswordStrength Strength, IReadOnlyList<string> Problems)
{
    /// <summary>Düzeltilecek bir şey kalmadığında true.</summary>
    public bool IsAcceptable => Problems.Count == 0;
}

/// <summary>Parola gücü kontrolleri.</summary>
public static class Password
{
    private static readonly HashSet<string> Common = new(StringComparer.OrdinalIgnoreCase)
    {
        "123456", "12345678", "123456789", "qwerty", "password", "111111",
        "123123", "abc123", "sifre", "şifre", "parola", "galatasaray",
        "fenerbahce", "besiktas", "trabzonspor", "türkiye", "turkiye",
    };

    /// <summary>
    /// Bir parolayı puanlar ve eksiklerini listeler: en kısa uzunluk, küçük harf,
    /// büyük harf, rakam, sembol ve çok bilinen bir parola olmaması.
    /// </summary>
    public static PasswordReport Check(string? password, int minLength = 8)
    {
        password ??= string.Empty;
        var problems = new List<string>();

        var hasLower = password.Any(char.IsLower);
        var hasUpper = password.Any(char.IsUpper);
        var hasDigit = password.Any(char.IsDigit);
        var hasSymbol = password.Any(c => !char.IsLetterOrDigit(c) && !char.IsWhiteSpace(c));

        if (password.Length < minLength)
            problems.Add($"En az {minLength} karakter olmalı.");
        if (!hasLower)
            problems.Add("En az bir küçük harf içermeli.");
        if (!hasUpper)
            problems.Add("En az bir büyük harf içermeli.");
        if (!hasDigit)
            problems.Add("En az bir rakam içermeli.");
        if (!hasSymbol)
            problems.Add("En az bir sembol (!, ?, # gibi) içermeli.");
        if (Common.Contains(password))
            problems.Add("Çok yaygın bir şifre, tahmin edilmesi kolay.");

        var kinds = new[] { hasLower, hasUpper, hasDigit, hasSymbol }.Count(x => x);
        var strength = password.Length < minLength || Common.Contains(password)
            ? PasswordStrength.VeryWeak
            : kinds switch
            {
                4 when password.Length >= 12 => PasswordStrength.Strong,
                4 or 3 => PasswordStrength.Good,
                2 => PasswordStrength.Fair,
                _ => PasswordStrength.Weak,
            };

        return new PasswordReport(strength, problems);
    }
}
