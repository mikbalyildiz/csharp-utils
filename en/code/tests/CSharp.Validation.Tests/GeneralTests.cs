namespace CSharp.Validation.Tests;

public class GeneralTests
{
    [Theory]
    [InlineData("ad.soyad@ornek.com.tr", true)]
    [InlineData("user+tag@mail.io", true)]
    [InlineData("no-at-sign.com", false)]
    [InlineData("a@b", false)]
    [InlineData("two..dots@x.com", false)]
    [InlineData("space in@x.com", false)]
    public void Email_IsValid(string input, bool expected) =>
        Assert.Equal(expected, Email.IsValid(input));

    [Theory]
    [InlineData("https://github.com/mikbalyildiz", true)]
    [InlineData("http://localhost:8080/api", true)]
    [InlineData("ftp://files.example.com", false)]
    [InlineData("github.com", false)]
    public void Url_IsValid(string input, bool expected) =>
        Assert.Equal(expected, Url.IsValid(input));

    [Theory]
    [InlineData("192.168.1.1", true)]
    [InlineData("0.0.0.0", true)]
    [InlineData("255.255.255.255", true)]
    [InlineData("256.1.1.1", false)]
    [InlineData("010.1.1.1", false)]
    [InlineData("1.2.3", false)]
    [InlineData("1", false)]
    public void IpAddress_IsV4(string input, bool expected) =>
        Assert.Equal(expected, IpAddress.IsV4(input));

    [Theory]
    [InlineData("::1", true)]
    [InlineData("2001:db8::ff00:42:8329", true)]
    [InlineData("192.168.1.1", false)]
    [InlineData("2001:db8::g", false)]
    public void IpAddress_IsV6(string input, bool expected) =>
        Assert.Equal(expected, IpAddress.IsV6(input));

    [Theory]
    [InlineData("00:1A:2B:3C:4D:5E", true)]
    [InlineData("00-1a-2b-3c-4d-5e", true)]
    [InlineData("00:1A-2B:3C:4D:5E", false)]
    [InlineData("00:1A:2B:3C:4D", false)]
    public void MacAddress_IsValid(string input, bool expected) =>
        Assert.Equal(expected, MacAddress.IsValid(input));

    [Theory]
    [InlineData("#fff", true)]
    [InlineData("#0072FF", true)]
    [InlineData("#0072FF80", true)]
    [InlineData("0072FF", false)]
    [InlineData("#12345", false)]
    public void HexColor_IsValid(string input, bool expected) =>
        Assert.Equal(expected, HexColor.IsValid(input));

    [Theory]
    [InlineData("4111 1111 1111 1111", true)]
    [InlineData("5555-5555-5555-4444", true)]
    [InlineData("4111111111111112", false)]
    [InlineData("abc", false)]
    public void Luhn_IsValid(string input, bool expected) =>
        Assert.Equal(expected, Luhn.IsValid(input));

    [Theory]
    [InlineData("4111111111111111", CardBrand.Visa)]
    [InlineData("5555555555554444", CardBrand.Mastercard)]
    [InlineData("2223003122003222", CardBrand.Mastercard)]
    [InlineData("378282246310005", CardBrand.Amex)]
    [InlineData("9792030000000000", CardBrand.Troy)]
    [InlineData("1234567890123456", CardBrand.Unknown)]
    public void Card_DetectBrand(string input, CardBrand expected) =>
        Assert.Equal(expected, Card.DetectBrand(input));

    [Theory]
    [InlineData("0-306-40615-2", true)]
    [InlineData("0306406153", false)]
    [InlineData("080442957X", true)]
    public void Isbn_IsValid10(string input, bool expected) =>
        Assert.Equal(expected, Isbn.IsValid10(input));

    [Theory]
    [InlineData("978-0-306-40615-7", true)]
    [InlineData("9780306406158", false)]
    [InlineData("1230306406157", false)]
    public void Isbn_IsValid13(string input, bool expected) =>
        Assert.Equal(expected, Isbn.IsValid13(input));

    [Fact]
    public void Password_Check()
    {
        Assert.Equal(PasswordStrength.VeryWeak, Password.Check("abc").Strength);
        Assert.Equal(PasswordStrength.VeryWeak, Password.Check("galatasaray").Strength);
        Assert.Equal(PasswordStrength.Weak, Password.Check("abcdefgh").Strength);
        Assert.Equal(PasswordStrength.Fair, Password.Check("abcdefg1").Strength);
        Assert.Equal(PasswordStrength.Good, Password.Check("Abcdefg1").Strength);
        Assert.Equal(PasswordStrength.Strong, Password.Check("Bayburt#2026!").Strength);

        var report = Password.Check("abcdefgh");
        Assert.False(report.IsAcceptable);
        Assert.Contains("En az bir rakam içermeli.", report.Problems);
        Assert.True(Password.Check("Bayburt#2026!").IsAcceptable);
    }

    [Theory]
    [InlineData("SGVsbG8=", true)]
    [InlineData("SGVsbG8", false)]
    [InlineData("!!!!", false)]
    public void Base64_IsValid(string input, bool expected) =>
        Assert.Equal(expected, Base64.IsValid(input));

    [Theory]
    [InlineData("{\"a\": [1, 2, 3]}", true)]
    [InlineData("42", true)]
    [InlineData("{a: 1}", false)]
    [InlineData("", false)]
    public void Json_IsWellFormed(string input, bool expected) =>
        Assert.Equal(expected, Json.IsWellFormed(input));

    [Theory]
    [InlineData("01.12.2026", true)]
    [InlineData("1.12.2026", true)]
    [InlineData("29.02.2028", true)]
    [InlineData("29.02.2026", false)]
    [InlineData("2026-12-01", false)]
    public void DateText_IsValidTr(string input, bool expected) =>
        Assert.Equal(expected, DateText.IsValidTr(input));
}
