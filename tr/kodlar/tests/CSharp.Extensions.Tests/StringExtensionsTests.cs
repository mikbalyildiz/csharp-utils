using CSharp.Extensions;

namespace CSharp.Extensions.Tests;

public class StringExtensionsTests
{
    [Theory]
    [InlineData(null, true)]
    [InlineData("", true)]
    [InlineData(" \t", true)]
    [InlineData(" a ", false)]
    public void IsNullOrBlank(string? input, bool expected) =>
        Assert.Equal(expected, input.IsNullOrBlank());

    [Theory]
    [InlineData("Merhaba dünya", 8, "Merhaba…")]
    [InlineData("kısa", 10, "kısa")]
    [InlineData("abcdef", 1, "a")]
    public void Truncate(string input, int max, string expected) =>
        Assert.Equal(expected, input.Truncate(max));

    [Theory]
    [InlineData("Çok Güzel Şeyler!", "cok-guzel-seyler")]
    [InlineData("  İstanbul'da IŞIK  ", "istanbul-da-isik")]
    [InlineData("C# 12 & .NET 8", "c-12-net-8")]
    [InlineData("---", "")]
    public void ToSlug(string input, string expected) =>
        Assert.Equal(expected, input.ToSlug());

    [Theory]
    [InlineData("istanbul", "İstanbul")]
    [InlineData("IŞIK ılık", "Işık Ilık")]
    public void ToTitleCaseTr(string input, string expected) =>
        Assert.Equal(expected, input.ToTitleCaseTr());

    [Fact]
    public void RemoveDiacritics_maps_turkish_letters() =>
        Assert.Equal("CcGgIiOoSsUu cafe", "ÇçĞğİıÖöŞşÜü café".RemoveDiacritics());

    [Theory]
    [InlineData("user first name", "userFirstName", "user_first_name", "user-first-name")]
    [InlineData("UserFirstName", "userFirstName", "user_first_name", "user-first-name")]
    [InlineData("user_first-name", "userFirstName", "user_first_name", "user-first-name")]
    public void Case_conversions(string input, string camel, string snake, string kebab)
    {
        Assert.Equal(camel, input.ToCamelCase());
        Assert.Equal(snake, input.ToSnakeCase());
        Assert.Equal(kebab, input.ToKebabCase());
    }

    [Fact]
    public void Left_and_Right()
    {
        Assert.Equal("Ank", "Ankara".Left(3));
        Assert.Equal("ara", "Ankara".Right(3));
        Assert.Equal("ab", "ab".Left(5));
        Assert.Equal("ab", "ab".Right(5));
    }

    [Fact]
    public void Reverse_keeps_combined_characters()
    {
        Assert.Equal("ışık", "kışı".Reverse());
        Assert.Equal("éa", "aé".Reverse());
    }

    [Fact]
    public void CountOccurrences()
    {
        Assert.Equal(3, "a,b,,c".CountOccurrences(","));
        Assert.Equal(2, "aaaa".CountOccurrences("aa"));
        Assert.Equal(2, "Ali ali".CountOccurrences("ALI", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Mask()
    {
        Assert.Equal("535*****56", "5355123456".Mask(3, 2));
        Assert.Equal("************3456", "4111111111113456".Mask());
        Assert.Equal("abc", "abc".Mask(2, 2));
    }

    [Fact]
    public void EqualsIgnoreCase()
    {
        Assert.True("Hello".EqualsIgnoreCase("hELLO"));
        Assert.True(((string?)null).EqualsIgnoreCase(null));
        Assert.False("a".EqualsIgnoreCase(null));
    }
}
