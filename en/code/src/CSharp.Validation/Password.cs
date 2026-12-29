namespace CSharp.Validation;

/// <summary>How strong a password is, from 0 (unusable) to 4 (strong).</summary>
public enum PasswordStrength
{
    /// <summary>Fails the minimum length.</summary>
    VeryWeak,
    /// <summary>Long enough but only one kind of character.</summary>
    Weak,
    /// <summary>Two kinds of character.</summary>
    Fair,
    /// <summary>Three kinds of character.</summary>
    Good,
    /// <summary>All four kinds and at least 12 characters.</summary>
    Strong,
}

/// <summary>The outcome of <see cref="Password.Check"/>.</summary>
/// <param name="Strength">Overall rating.</param>
/// <param name="Problems">What to fix, in plain Turkish, ready to show to a user.</param>
public sealed record PasswordReport(PasswordStrength Strength, IReadOnlyList<string> Problems)
{
    /// <summary>True when there is nothing left to fix.</summary>
    public bool IsAcceptable => Problems.Count == 0;
}

/// <summary>Password strength checks.</summary>
public static class Password
{
    private static readonly HashSet<string> Common = new(StringComparer.OrdinalIgnoreCase)
    {
        "123456", "12345678", "123456789", "qwerty", "password", "111111",
        "123123", "abc123", "sifre", "şifre", "parola", "galatasaray",
        "fenerbahce", "besiktas", "trabzonspor", "türkiye", "turkiye",
    };

    /// <summary>
    /// Rates a password and lists what is missing: minimum length, lower
    /// case, upper case, digit, symbol, and not being a well-known password.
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
