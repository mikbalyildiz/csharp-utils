namespace SifreAraci.Generation;

/// <summary>Settings that control character-based password generation.</summary>
public sealed record PasswordOptions
{
    public const int MinLength = 4;
    public const int MaxLength = 256;

    public int Length { get; init; } = 16;
    public bool IncludeLowercase { get; init; } = true;
    public bool IncludeUppercase { get; init; } = true;
    public bool IncludeDigits { get; init; } = true;
    public bool IncludeSymbols { get; init; } = true;
    public bool ExcludeAmbiguous { get; init; }
}

/// <summary>Settings that control word-based passphrase generation.</summary>
public sealed record PassphraseOptions
{
    public const int MinWords = 3;
    public const int MaxWords = 20;

    public int WordCount { get; init; } = 6;
    public string Separator { get; init; } = "-";
    public bool Capitalize { get; init; }
    public bool AppendNumber { get; init; }
}
