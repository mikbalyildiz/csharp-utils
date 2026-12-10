namespace SifreAraci.Analysis;

/// <summary>Character classes that can appear in a password.</summary>
[Flags]
public enum CharacterClass
{
    None = 0,
    Lowercase = 1,
    Uppercase = 2,
    Digit = 4,
    Symbol = 8,
    TurkishLetter = 16,
    OtherUnicode = 32,
}

/// <summary>Kinds of weaknesses the analyzer can detect.</summary>
public enum PatternKind
{
    Repeat,
    Sequence,
    KeyboardWalk,
    CommonWord,
}

/// <summary>A weak segment found inside a password.</summary>
public sealed record PatternMatch(PatternKind Kind, int Start, string Segment)
{
    public int End => Start + Segment.Length - 1;
}

/// <summary>Overall strength bucket, from 0 (very weak) to 4 (very strong).</summary>
public enum StrengthLevel
{
    VeryWeak = 0,
    Weak = 1,
    Fair = 2,
    Strong = 3,
    VeryStrong = 4,
}

/// <summary>The full result of a password strength analysis.</summary>
public sealed record StrengthReport
{
    public required int Length { get; init; }
    public required CharacterClass Classes { get; init; }
    public required int PoolSize { get; init; }
    public required double RawEntropyBits { get; init; }
    public required double EntropyBits { get; init; }
    public required bool IsCommonPassword { get; init; }
    public required IReadOnlyList<PatternMatch> Patterns { get; init; }
    public required StrengthLevel Level { get; init; }
    public required double CrackTimeSeconds { get; init; }
    public required IReadOnlyList<string> Suggestions { get; init; }
}
