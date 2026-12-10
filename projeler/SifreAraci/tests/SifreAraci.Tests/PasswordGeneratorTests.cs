using SifreAraci.Generation;
using SifreAraci.Resources;

namespace SifreAraci.Tests;

public class PasswordGeneratorTests
{
    private readonly PasswordGenerator _generator = new(EmbeddedLists.TurkishWords);

    [Theory]
    [InlineData(4)]
    [InlineData(16)]
    [InlineData(64)]
    public void Generate_ReturnsRequestedLength(int length)
    {
        string password = _generator.Generate(new PasswordOptions { Length = length });
        Assert.Equal(length, password.Length);
    }

    [Fact]
    public void Generate_ContainsEveryEnabledClass()
    {
        for (int i = 0; i < 50; i++)
        {
            string password = _generator.Generate(new PasswordOptions { Length = 8 });
            Assert.Contains(password, char.IsLower);
            Assert.Contains(password, char.IsUpper);
            Assert.Contains(password, char.IsDigit);
            Assert.Contains(password, c => PasswordGenerator.Symbols.Contains(c));
        }
    }

    [Fact]
    public void Generate_RespectsDisabledDigitsAndSymbols()
    {
        var options = new PasswordOptions { Length = 200, IncludeDigits = false, IncludeSymbols = false };
        string password = _generator.Generate(options);
        Assert.All(password, c => Assert.True(char.IsAsciiLetter(c)));
    }

    [Fact]
    public void Generate_ExcludesAmbiguousCharacters()
    {
        var options = new PasswordOptions { Length = 256, ExcludeAmbiguous = true };
        string password = _generator.Generate(options);
        Assert.DoesNotContain(password, c => PasswordGenerator.Ambiguous.Contains(c));
    }

    [Fact]
    public void Generate_ProducesDifferentValues()
    {
        var results = Enumerable.Range(0, 20).Select(_ => _generator.Generate(new PasswordOptions())).ToHashSet();
        Assert.Equal(20, results.Count);
    }

    [Theory]
    [InlineData(3)]
    [InlineData(257)]
    public void Generate_RejectsInvalidLength(int length)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => _generator.Generate(new PasswordOptions { Length = length }));
    }

    [Fact]
    public void Generate_RejectsWhenNoClassEnabled()
    {
        var options = new PasswordOptions
        {
            IncludeLowercase = false, IncludeUppercase = false, IncludeDigits = false, IncludeSymbols = false,
        };
        Assert.Throws<ArgumentException>(() => _generator.Generate(options));
    }

    [Fact]
    public void PasswordEntropy_MatchesPoolSize()
    {
        var options = new PasswordOptions { Length = 10, IncludeSymbols = false, IncludeUppercase = false };
        Assert.Equal(10 * Math.Log2(36), PasswordGenerator.PasswordEntropy(options), 6);
    }

    [Fact]
    public void GeneratePassphrase_UsesWordsFromList()
    {
        var options = new PassphraseOptions { WordCount = 6, Separator = " " };
        string phrase = _generator.GeneratePassphrase(options);
        string[] words = phrase.Split(' ');
        Assert.Equal(6, words.Length);
        Assert.All(words, w => Assert.Contains(w, EmbeddedLists.TurkishWords));
    }

    [Fact]
    public void GeneratePassphrase_CapitalizesAndAppendsNumber()
    {
        var options = new PassphraseOptions { WordCount = 4, Capitalize = true, AppendNumber = true };
        string[] parts = _generator.GeneratePassphrase(options).Split('-');
        Assert.Equal(5, parts.Length);
        Assert.All(parts[..4], p => Assert.True(char.IsUpper(p[0])));
        Assert.InRange(int.Parse(parts[4]), 10, 99);
    }

    [Theory]
    [InlineData('i', 'İ')]
    [InlineData('ı', 'I')]
    [InlineData('ş', 'Ş')]
    [InlineData('a', 'A')]
    public void ToUpperTurkish_FollowsTurkishRules(char input, char expected)
    {
        Assert.Equal(expected, PasswordGenerator.ToUpperTurkish(input));
    }

    [Fact]
    public void PassphraseEntropy_UsesWordListSize()
    {
        var options = new PassphraseOptions { WordCount = 6 };
        Assert.Equal(6 * Math.Log2(_generator.WordListSize), _generator.PassphraseEntropy(options), 6);
    }

    [Fact]
    public void EmbeddedLists_HaveExpectedSizes()
    {
        Assert.InRange(EmbeddedLists.TurkishWords.Count, 280, 400);
        Assert.InRange(EmbeddedLists.CommonPasswords.Count, 190, 220);
        Assert.True(EmbeddedLists.IsCommonPassword("PASSWORD"));
    }
}
