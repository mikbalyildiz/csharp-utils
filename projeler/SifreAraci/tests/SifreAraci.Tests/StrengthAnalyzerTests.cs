using SifreAraci.Analysis;
using SifreAraci.Resources;

namespace SifreAraci.Tests;

public class StrengthAnalyzerTests
{
    private readonly StrengthAnalyzer _analyzer = new(EmbeddedLists.CommonPasswords);

    [Theory]
    [InlineData("123456")]
    [InlineData("password")]
    [InlineData("Galatasaray")]
    public void CommonPasswords_AreVeryWeak(string password)
    {
        StrengthReport report = _analyzer.Analyze(password);
        Assert.True(report.IsCommonPassword);
        Assert.Equal(StrengthLevel.VeryWeak, report.Level);
        Assert.True(report.EntropyBits < 10);
    }

    [Fact]
    public void RandomLongPassword_IsVeryStrong()
    {
        StrengthReport report = _analyzer.Analyze("Tr7#kL9!vQ2@xZ5m");
        Assert.Equal(StrengthLevel.VeryStrong, report.Level);
        Assert.Empty(report.Patterns);
        Assert.Equal(95, report.PoolSize);
    }

    [Fact]
    public void DetectsCharacterClasses()
    {
        CharacterClass classes = StrengthAnalyzer.DetectClasses("aB3!ş");
        Assert.Equal(
            CharacterClass.Lowercase | CharacterClass.Uppercase | CharacterClass.Digit |
            CharacterClass.Symbol | CharacterClass.TurkishLetter,
            classes);
    }

    [Theory]
    [InlineData("xKaaaa9#", PatternKind.Repeat, "aaaa")]
    [InlineData("Zp!abcde", PatternKind.Sequence, "abcde")]
    [InlineData("Zp!ZYXW", PatternKind.Sequence, "ZYXW")]
    [InlineData("Zp!9876", PatternKind.KeyboardWalk, "9876")]
    [InlineData("Mx!asdfg7", PatternKind.KeyboardWalk, "asdfg")]
    [InlineData("Mx!poiuy7", PatternKind.KeyboardWalk, "poiuy")]
    [InlineData("1qaz2wsx!", PatternKind.KeyboardWalk, "1qaz2wsx")]
    [InlineData("Monkey123!", PatternKind.CommonWord, "Monkey123")]
    public void DetectsPatterns(string password, PatternKind kind, string segment)
    {
        StrengthReport report = _analyzer.Analyze(password);
        Assert.Contains(report.Patterns, p => p.Kind == kind && p.Segment == segment);
    }

    [Fact]
    public void Patterns_ReduceEffectiveEntropy()
    {
        StrengthReport report = _analyzer.Analyze("Qwerty2024!");
        Assert.True(report.EntropyBits < report.RawEntropyBits);
        Assert.Contains(report.Patterns, p => p.Kind == PatternKind.KeyboardWalk);
    }

    [Fact]
    public void LongerPasswordsScoreHigher()
    {
        double shortBits = _analyzer.Analyze("Xk9#").EntropyBits;
        double longBits = _analyzer.Analyze("Xk9#Lm2$Pq7&").EntropyBits;
        Assert.True(longBits > shortBits);
    }

    [Theory]
    [InlineData(10, StrengthLevel.VeryWeak)]
    [InlineData(30, StrengthLevel.Weak)]
    [InlineData(50, StrengthLevel.Fair)]
    [InlineData(70, StrengthLevel.Strong)]
    [InlineData(100, StrengthLevel.VeryStrong)]
    public void LevelFor_UsesEntropyThresholds(double bits, StrengthLevel expected)
    {
        Assert.Equal(expected, StrengthAnalyzer.LevelFor(bits));
    }

    [Fact]
    public void CrackTime_GrowsWithEntropy()
    {
        StrengthReport weak = _analyzer.Analyze("kedi");
        StrengthReport strong = _analyzer.Analyze("Tr7#kL9!vQ2@xZ5m");
        Assert.True(strong.CrackTimeSeconds > weak.CrackTimeSeconds);
    }

    [Fact]
    public void Suggestions_AreGivenInTurkish()
    {
        StrengthReport report = _analyzer.Analyze("abc");
        Assert.Contains(report.Suggestions, s => s.Contains("en az 12 karakter"));
        Assert.Contains(report.Suggestions, s => s.Contains("Büyük harf"));
        Assert.Contains(report.Suggestions, s => s.Contains("Ardışık"));
    }

    [Fact]
    public void EmptyPassword_IsHandled()
    {
        StrengthReport report = _analyzer.Analyze("");
        Assert.Equal(0, report.EntropyBits);
        Assert.Equal(StrengthLevel.VeryWeak, report.Level);
    }
}
