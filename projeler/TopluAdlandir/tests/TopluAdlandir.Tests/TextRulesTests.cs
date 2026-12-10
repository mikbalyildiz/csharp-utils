using TopluAdlandir.Core;

namespace TopluAdlandir.Tests;

public class TextRulesTests
{
    [Fact]
    public void PlainReplace_ReplacesEveryOccurrence()
    {
        Assert.Equal("b-b.txt", TextRules.FindReplace("a-a.txt", "a", "b", useRegex: false));
    }

    [Fact]
    public void RegexReplace_SupportsGroups()
    {
        Assert.Equal("2024-05_IMG.jpg", TextRules.FindReplace("IMG_2024-05.jpg", @"^(\w+)_(\d{4}-\d{2})", "$2_$1", useRegex: true));
    }

    [Fact]
    public void Template_ExpandsAllTokens()
    {
        var date = new DateTime(2025, 7, 14);
        string result = TextRules.ApplyTemplate("{tarih}_{ad}_{n:000}{ext}", "deniz", ".jpg", 7, date);
        Assert.Equal("2025-07-14_deniz_007.jpg", result);
    }

    [Fact]
    public void Template_CustomDateFormat()
    {
        Assert.Equal("20250714", TextRules.ApplyTemplate("{tarih:yyyyMMdd}", "x", "", 1, new DateTime(2025, 7, 14)));
    }

    [Fact]
    public void TurkishCase_HandlesDottedAndDotlessI()
    {
        Assert.Equal("ıspanak iğde", TextRules.ToTurkishLower("ISPANAK İĞDE"));
        Assert.Equal("İSTANBUL ILGAZ", TextRules.ToTurkishUpper("istanbul ılgaz"));
    }

    [Fact]
    public void CleanTurkish_MapsLettersAndSpaces()
    {
        Assert.Equal("Cigdem-sogus-Uzum-I.txt", TextRules.CleanTurkish("Çiğdem şoğuş Üzüm İ.txt"));
    }
}
