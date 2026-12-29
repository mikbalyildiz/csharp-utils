namespace CSharp.Validation;

/// <summary>Kart numaralarında ve birçok başka kimlikte kullanılan Luhn (mod 10) sağlaması.</summary>
public static class Luhn
{
    /// <summary><paramref name="value"/> rakamları Luhn kontrolünden geçerse true. Boşluk ve tireler yok sayılır.</summary>
    public static bool IsValid(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return false;

        var digits = value.Where(c => c is not (' ' or '-')).ToArray();
        if (digits.Length < 2 || !digits.All(char.IsAsciiDigit))
            return false;

        var sum = 0;
        var doubleIt = false;
        for (var i = digits.Length - 1; i >= 0; i--)
        {
            var d = digits[i] - '0';
            if (doubleIt)
            {
                d *= 2;
                if (d > 9)
                    d -= 9;
            }
            sum += d;
            doubleIt = !doubleIt;
        }
        return sum % 10 == 0;
    }
}

/// <summary>Ödeme kartı ağları.</summary>
public enum CardBrand
{
    /// <summary>Tanınmadı.</summary>
    Unknown,
    /// <summary>Visa.</summary>
    Visa,
    /// <summary>Mastercard.</summary>
    Mastercard,
    /// <summary>American Express.</summary>
    Amex,
    /// <summary>Troy, Türkiye'nin yerli kart ağı.</summary>
    Troy,
}

/// <summary>Ödeme kartı yardımcıları.</summary>
public static class Card
{
    /// <summary>
    /// Kart ağını numaranın ön ekinden ve uzunluğundan tahmin eder. Luhn
    /// hanesini kontrol etmez; <see cref="Luhn.IsValid"/> ile birlikte kullanın.
    /// </summary>
    public static CardBrand DetectBrand(string? number)
    {
        if (string.IsNullOrWhiteSpace(number))
            return CardBrand.Unknown;

        var digits = new string(number.Where(char.IsAsciiDigit).ToArray());
        if (digits.Length < 13)
            return CardBrand.Unknown;

        var two = int.Parse(digits[..2]);
        var four = int.Parse(digits[..4]);

        if (digits.StartsWith("9792", StringComparison.Ordinal) && digits.Length == 16)
            return CardBrand.Troy;
        if (two is 34 or 37 && digits.Length == 15)
            return CardBrand.Amex;
        if ((two is >= 51 and <= 55 || four is >= 2221 and <= 2720) && digits.Length == 16)
            return CardBrand.Mastercard;
        if (digits[0] == '4' && digits.Length is 13 or 16 or 19)
            return CardBrand.Visa;
        return CardBrand.Unknown;
    }
}

/// <summary>Uluslararası Standart Kitap Numaraları (ISBN).</summary>
public static class Isbn
{
    /// <summary>Geçerli bir ISBN-10 için true. Tire ve boşluklar yok sayılır; son karakter 'X' olabilir.</summary>
    public static bool IsValid10(string? value)
    {
        var isbn = Clean(value);
        if (isbn.Length != 10)
            return false;

        var sum = 0;
        for (var i = 0; i < 10; i++)
        {
            int digit;
            if (char.IsAsciiDigit(isbn[i]))
                digit = isbn[i] - '0';
            else if (i == 9 && isbn[i] is 'X' or 'x')
                digit = 10;
            else
                return false;
            sum += digit * (10 - i);
        }
        return sum % 11 == 0;
    }

    /// <summary>Geçerli bir ISBN-13 (978 ya da 979 ön ekli) için true.</summary>
    public static bool IsValid13(string? value)
    {
        var isbn = Clean(value);
        if (isbn.Length != 13 || !isbn.All(char.IsAsciiDigit))
            return false;
        if (!isbn.StartsWith("978", StringComparison.Ordinal) && !isbn.StartsWith("979", StringComparison.Ordinal))
            return false;

        var sum = 0;
        for (var i = 0; i < 13; i++)
            sum += (isbn[i] - '0') * (i % 2 == 0 ? 1 : 3);
        return sum % 10 == 0;
    }

    private static string Clean(string? value) =>
        value is null ? string.Empty : value.Replace("-", string.Empty).Replace(" ", string.Empty);
}
