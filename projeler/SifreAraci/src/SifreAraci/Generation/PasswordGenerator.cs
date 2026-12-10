using System.Security.Cryptography;
using System.Text;

namespace SifreAraci.Generation;

/// <summary>
/// Generates passwords and passphrases using a cryptographically secure
/// random number generator. Every random choice goes through
/// <see cref="RandomNumberGenerator.GetInt32(int)"/>, which is unbiased.
/// </summary>
public sealed class PasswordGenerator
{
    public const string Lowercase = "abcdefghijklmnopqrstuvwxyz";
    public const string Uppercase = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
    public const string Digits = "0123456789";
    public const string Symbols = "!@#$%^&*()-_=+[]{};:,.?/~";

    /// <summary>Characters that are easily confused with one another when read or typed.</summary>
    public const string Ambiguous = "Il1O0o|`'\";:,.";

    private readonly IReadOnlyList<string> _words;

    public PasswordGenerator(IReadOnlyList<string> words)
    {
        ArgumentNullException.ThrowIfNull(words);
        if (words.Count < 2)
        {
            throw new ArgumentException("The word list must contain at least two words.", nameof(words));
        }

        _words = words;
    }

    /// <summary>Number of words available for passphrase generation.</summary>
    public int WordListSize => _words.Count;

    /// <summary>
    /// Generates a password that contains at least one character from every
    /// enabled character class.
    /// </summary>
    public string Generate(PasswordOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (options.Length is < PasswordOptions.MinLength or > PasswordOptions.MaxLength)
        {
            throw new ArgumentOutOfRangeException(nameof(options),
                $"Length must be between {PasswordOptions.MinLength} and {PasswordOptions.MaxLength}.");
        }

        List<string> classes = BuildCharacterClasses(options);
        if (classes.Count == 0)
        {
            throw new ArgumentException("At least one character class must be enabled.", nameof(options));
        }

        string pool = string.Concat(classes);
        var chars = new char[options.Length];

        // Guarantee one character from each class, then fill the rest from the full pool.
        for (int i = 0; i < classes.Count; i++)
        {
            chars[i] = Pick(classes[i]);
        }

        for (int i = classes.Count; i < chars.Length; i++)
        {
            chars[i] = Pick(pool);
        }

        Shuffle(chars);
        return new string(chars);
    }

    /// <summary>Returns the full alphabet a password would be drawn from with the given options.</summary>
    public static string GetCharacterPool(PasswordOptions options) => string.Concat(BuildCharacterClasses(options));

    /// <summary>Generates a passphrase made of randomly chosen words.</summary>
    public string GeneratePassphrase(PassphraseOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (options.WordCount is < PassphraseOptions.MinWords or > PassphraseOptions.MaxWords)
        {
            throw new ArgumentOutOfRangeException(nameof(options),
                $"Word count must be between {PassphraseOptions.MinWords} and {PassphraseOptions.MaxWords}.");
        }

        var parts = new List<string>(options.WordCount);
        for (int i = 0; i < options.WordCount; i++)
        {
            string word = _words[RandomNumberGenerator.GetInt32(_words.Count)];
            if (options.Capitalize && word.Length > 0)
            {
                word = ToUpperTurkish(word[0]) + word[1..];
            }

            parts.Add(word);
        }

        var builder = new StringBuilder(string.Join(options.Separator, parts));
        if (options.AppendNumber)
        {
            builder.Append(options.Separator).Append(RandomNumberGenerator.GetInt32(10, 100));
        }

        return builder.ToString();
    }

    /// <summary>Theoretical entropy of a generated passphrase, in bits.</summary>
    public double PassphraseEntropy(PassphraseOptions options)
    {
        double bits = options.WordCount * Math.Log2(_words.Count);
        if (options.AppendNumber)
        {
            bits += Math.Log2(90);
        }

        return bits;
    }

    /// <summary>Theoretical entropy of a generated password, in bits.</summary>
    public static double PasswordEntropy(PasswordOptions options)
    {
        int poolSize = GetCharacterPool(options).Length;
        return poolSize == 0 ? 0 : options.Length * Math.Log2(poolSize);
    }

    private static List<string> BuildCharacterClasses(PasswordOptions options)
    {
        var classes = new List<string>(4);
        AddClass(classes, options.IncludeLowercase, Lowercase, options.ExcludeAmbiguous);
        AddClass(classes, options.IncludeUppercase, Uppercase, options.ExcludeAmbiguous);
        AddClass(classes, options.IncludeDigits, Digits, options.ExcludeAmbiguous);
        AddClass(classes, options.IncludeSymbols, Symbols, options.ExcludeAmbiguous);
        return classes;
    }

    private static void AddClass(List<string> classes, bool enabled, string characters, bool excludeAmbiguous)
    {
        if (!enabled)
        {
            return;
        }

        string filtered = excludeAmbiguous
            ? new string(characters.Where(c => !Ambiguous.Contains(c)).ToArray())
            : characters;

        if (filtered.Length > 0)
        {
            classes.Add(filtered);
        }
    }

    /// <summary>
    /// Upper-cases a single letter using Turkish rules ("i" becomes "İ", "ı" becomes "I")
    /// without depending on ICU culture data being available.
    /// </summary>
    public static char ToUpperTurkish(char c) => c switch
    {
        'i' => 'İ',
        'ı' => 'I',
        _ => char.ToUpperInvariant(c),
    };

    private static char Pick(string source) => source[RandomNumberGenerator.GetInt32(source.Length)];

    private static void Shuffle(char[] items)
    {
        // Fisher-Yates shuffle driven by the secure generator.
        for (int i = items.Length - 1; i > 0; i--)
        {
            int j = RandomNumberGenerator.GetInt32(i + 1);
            (items[i], items[j]) = (items[j], items[i]);
        }
    }
}
