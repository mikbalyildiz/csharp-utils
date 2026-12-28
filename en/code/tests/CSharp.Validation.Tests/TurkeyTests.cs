using CSharp.Validation.Turkey;

namespace CSharp.Validation.Tests;

public class TurkeyTests
{
    [Theory]
    [InlineData("10000000146", true)]
    [InlineData("10000000147", false)] // wrong 11th digit
    [InlineData("10000000156", false)] // wrong 10th digit
    [InlineData("01234567890", false)] // leading zero
    [InlineData("1000000014", false)]  // too short
    [InlineData("1000000014a", false)]
    [InlineData(null, false)]
    public void TcKimlik_IsValid(string? input, bool expected) =>
        Assert.Equal(expected, TcKimlik.IsValid(input));

    [Fact]
    public void TcKimlik_generated_numbers_are_valid()
    {
        var random = new Random(2026);
        for (var i = 0; i < 1000; i++)
            Assert.True(TcKimlik.IsValid(TcKimlik.GenerateForTest(random)));
    }

    [Theory]
    [InlineData("1234567890", true)]
    [InlineData("9876543217", true)]
    [InlineData("0000000019", true)]
    [InlineData("1234567891", false)]
    [InlineData("123456789", false)]
    [InlineData("12345678ab", false)]
    public void Vkn_IsValid(string input, bool expected) =>
        Assert.Equal(expected, Vkn.IsValid(input));

    [Theory]
    [InlineData("TR33 0006 1005 1978 6457 8413 26", true)]
    [InlineData("tr330006100519786457841326", true)]
    [InlineData("TR33 0006 1005 1978 6457 8413 27", false)]
    [InlineData("GB82 WEST 1234 5698 7654 32", true)]
    [InlineData("TR33", false)]
    public void Iban_IsValid(string input, bool expected) =>
        Assert.Equal(expected, Iban.IsValid(input));

    [Fact]
    public void Iban_IsValidTr_rejects_foreign_ibans()
    {
        Assert.True(Iban.IsValidTr("TR330006100519786457841326"));
        Assert.False(Iban.IsValidTr("GB82WEST12345698765432"));
    }

    [Fact]
    public void Iban_Format_groups_by_four() =>
        Assert.Equal("TR33 0006 1005 1978 6457 8413 26", Iban.Format("tr330006100519786457841326"));

    [Theory]
    [InlineData("0532 123 45 67", "+905321234567")]
    [InlineData("+90 (532) 123-4567", "+905321234567")]
    [InlineData("905321234567", "+905321234567")]
    [InlineData("5321234567", "+905321234567")]
    [InlineData("0 312 555 12 34", "+903125551234")]
    [InlineData("0850 222 33 44", "+908502223344")]
    [InlineData("0132 123 45 67", null)]
    [InlineData("12345", null)]
    [InlineData("", null)]
    public void Phone_NormalizeTr(string input, string? expected) =>
        Assert.Equal(expected, Phone.NormalizeTr(input));

    [Fact]
    public void Phone_validity_and_mobile_detection()
    {
        Assert.True(Phone.IsValidTr("0532 123 45 67"));
        Assert.True(Phone.IsMobileTr("0532 123 45 67"));
        Assert.False(Phone.IsMobileTr("0312 555 12 34"));
        Assert.False(Phone.IsValidTr("abc"));
    }

    [Theory]
    [InlineData("34 A 1234", true)]
    [InlineData("06 AB 123", true)]
    [InlineData("25 ABC 12", true)]
    [InlineData("25abc123", true)]
    [InlineData("82 ABC 123", false)] // no province 82
    [InlineData("00 AB 123", false)]
    [InlineData("34 ABCD 12", false)]
    [InlineData("34 ABC 1234", false)]
    [InlineData("34 AB 12", false)]
    public void Plate_IsValid(string input, bool expected) =>
        Assert.Equal(expected, Plate.IsValid(input));

    [Fact]
    public void Plate_CityOf() => Assert.Equal("Erzurum", Plate.CityOf("25 ABC 123"));

    [Theory]
    [InlineData("25240", true)]
    [InlineData("06100", true)]
    [InlineData("82000", false)]
    [InlineData("2524", false)]
    public void PostalCode_IsValidTr(string input, bool expected) =>
        Assert.Equal(expected, PostalCode.IsValidTr(input));

    [Fact]
    public void City_lookups()
    {
        Assert.Equal(81, City.Count);
        Assert.Equal("Adana", City.FromPlateCode(1));
        Assert.Equal("İstanbul", City.FromPlateCode(34));
        Assert.Equal("Bayburt", City.FromPlateCode(69));
        Assert.Equal("Düzce", City.FromPlateCode(81));
        Assert.Null(City.FromPlateCode(0));
        Assert.Equal(44, City.ToPlateCode("malatya"));
        Assert.Equal(34, City.ToPlateCode("İSTANBUL"));
        Assert.Null(City.ToPlateCode("Atlantis"));
    }
}
