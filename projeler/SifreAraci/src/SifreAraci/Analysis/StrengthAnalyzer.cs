namespace SifreAraci.Analysis;

/// <summary>
/// Estimates password strength from its character pool, length and the
/// predictable patterns it contains. The model is intentionally simple and
/// transparent: every character that belongs to a detected pattern (except
/// the first one of each pattern) is treated as contributing no entropy.
/// </summary>
public sealed class StrengthAnalyzer
{
    /// <summary>Guesses per second assumed for an offline attack against a fast hash on modern GPUs.</summary>
    public const double GuessesPerSecond = 1e10;

    public const int MinRecommendedLength = 12;
    private const int MinPatternLength = 3;
    private const int MinKeyboardWalkLength = 4;
    private const int MinEmbeddedCommonLength = 5;

    private const string TurkishLetters = "çğıöşüÇĞİÖŞÜ";

    // Rows and diagonals of US-QWERTY and Turkish-Q layouts.
    private static readonly string[] KeyboardRows =
    {
        "`1234567890-=",
        "qwertyuiop[]",
        "asdfghjkl;'",
        "zxcvbnm,./",
        "qwertyuıopğü",
        "asdfghjklşi",
        "zxcvbnmöç",
        "1qaz2wsx3edc4rfv5tgb6yhn7ujm8ik9ol0p",
        "qazwsxedcrfvtgbyhnujmikolp",
        "!@#$%^&*()_+",
    };

    private readonly IReadOnlyList<string> _commonPasswords;
    private readonly HashSet<string> _commonSet;

    public StrengthAnalyzer(IReadOnlyList<string> commonPasswords)
    {
        ArgumentNullException.ThrowIfNull(commonPasswords);
        _commonPasswords = commonPasswords;
        _commonSet = new HashSet<string>(commonPasswords, StringComparer.OrdinalIgnoreCase);
    }

    public StrengthReport Analyze(string password)
    {
        ArgumentNullException.ThrowIfNull(password);

        CharacterClass classes = DetectClasses(password);
        int poolSize = PoolSize(classes);
        double bitsPerChar = poolSize > 0 ? Math.Log2(poolSize) : 0;
        double rawEntropy = password.Length * bitsPerChar;

        bool isCommon = _commonSet.Contains(password);
        List<PatternMatch> patterns = FindPatterns(password);

        double entropy;
        if (isCommon)
        {
            // An attacker tries list entries in order, so the cost is roughly the rank.
            int rank = IndexOfCommon(password);
            entropy = Math.Log2(rank + 2);
        }
        else
        {
            int redundant = CountRedundantCharacters(password.Length, patterns);
            entropy = (password.Length - redundant) * bitsPerChar;
        }

        StrengthLevel level = isCommon ? StrengthLevel.VeryWeak : LevelFor(entropy);
        double crackSeconds = Math.Pow(2, entropy) / 2 / GuessesPerSecond;

        return new StrengthReport
        {
            Length = password.Length,
            Classes = classes,
            PoolSize = poolSize,
            RawEntropyBits = rawEntropy,
            EntropyBits = entropy,
            IsCommonPassword = isCommon,
            Patterns = patterns,
            Level = level,
            CrackTimeSeconds = crackSeconds,
            Suggestions = BuildSuggestions(password, classes, patterns, isCommon, level),
        };
    }

    public static CharacterClass DetectClasses(string password)
    {
        var classes = CharacterClass.None;
        foreach (char c in password)
        {
            classes |= Classify(c);
        }

        return classes;
    }

    public static int PoolSize(CharacterClass classes)
    {
        int size = 0;
        if (classes.HasFlag(CharacterClass.Lowercase)) size += 26;
        if (classes.HasFlag(CharacterClass.Uppercase)) size += 26;
        if (classes.HasFlag(CharacterClass.Digit)) size += 10;
        if (classes.HasFlag(CharacterClass.Symbol)) size += 33;
        if (classes.HasFlag(CharacterClass.TurkishLetter)) size += TurkishLetters.Length;
        if (classes.HasFlag(CharacterClass.OtherUnicode)) size += 100;
        return size;
    }

    public static StrengthLevel LevelFor(double entropyBits) => entropyBits switch
    {
        < 28 => StrengthLevel.VeryWeak,
        < 36 => StrengthLevel.Weak,
        < 60 => StrengthLevel.Fair,
        < 80 => StrengthLevel.Strong,
        _ => StrengthLevel.VeryStrong,
    };

    /// <summary>Finds repeats, sequences, keyboard walks and embedded common passwords.</summary>
    public List<PatternMatch> FindPatterns(string password)
    {
        var matches = new List<PatternMatch>();
        string lower = password.ToLowerInvariant();

        matches.AddRange(FindKeyboardWalks(lower, password));
        matches.AddRange(FindSequences(lower, password)
            .Where(s => !matches.Any(m => m.Start <= s.Start && m.End >= s.End)));
        matches.AddRange(FindRepeats(password));
        matches.AddRange(FindEmbeddedCommon(lower, password));

        matches.Sort((a, b) => a.Start != b.Start ? a.Start.CompareTo(b.Start) : a.Kind.CompareTo(b.Kind));
        return matches;
    }

    private static IEnumerable<PatternMatch> FindRepeats(string password)
    {
        int i = 0;
        while (i < password.Length)
        {
            int j = i;
            while (j + 1 < password.Length && password[j + 1] == password[i])
            {
                j++;
            }

            int length = j - i + 1;
            if (length >= MinPatternLength)
            {
                yield return new PatternMatch(PatternKind.Repeat, i, password.Substring(i, length));
            }

            i = j + 1;
        }
    }

    private static IEnumerable<PatternMatch> FindSequences(string lower, string original)
    {
        int i = 0;
        while (i < lower.Length - 1)
        {
            int step = lower[i + 1] - lower[i];
            if ((step != 1 && step != -1) || !IsSequenceChar(lower[i]) || !IsSequenceChar(lower[i + 1]))
            {
                i++;
                continue;
            }

            int j = i + 1;
            while (j + 1 < lower.Length && lower[j + 1] - lower[j] == step && IsSequenceChar(lower[j + 1]))
            {
                j++;
            }

            int length = j - i + 1;
            if (length >= MinPatternLength)
            {
                yield return new PatternMatch(PatternKind.Sequence, i, original.Substring(i, length));
            }

            i = j;
        }
    }

    private static IEnumerable<PatternMatch> FindKeyboardWalks(string lower, string original)
    {
        int i = 0;
        while (i < lower.Length)
        {
            int best = 0;
            for (int length = MinKeyboardWalkLength; i + length <= lower.Length; length++)
            {
                string candidate = lower.Substring(i, length);
                if (IsOnKeyboardRow(candidate))
                {
                    best = length;
                }
                else
                {
                    break;
                }
            }

            if (best > 0)
            {
                yield return new PatternMatch(PatternKind.KeyboardWalk, i, original.Substring(i, best));
                i += best;
            }
            else
            {
                i++;
            }
        }
    }

    private IEnumerable<PatternMatch> FindEmbeddedCommon(string lower, string original)
    {
        if (_commonSet.Contains(original))
        {
            yield break;
        }

        // Report only the longest list entry that appears inside the password.
        string? longest = _commonPasswords
            .Where(p => p.Length >= MinEmbeddedCommonLength && p.Length < lower.Length)
            .Where(p => lower.Contains(p, StringComparison.Ordinal))
            .OrderByDescending(p => p.Length)
            .FirstOrDefault();

        if (longest is not null)
        {
            int index = lower.IndexOf(longest, StringComparison.Ordinal);
            yield return new PatternMatch(PatternKind.CommonWord, index, original.Substring(index, longest.Length));
        }
    }

    private static bool IsOnKeyboardRow(string candidate)
    {
        foreach (string row in KeyboardRows)
        {
            if (row.Contains(candidate, StringComparison.Ordinal))
            {
                return true;
            }

            string reversed = new string(candidate.Reverse().ToArray());
            if (row.Contains(reversed, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsSequenceChar(char c) => c is (>= 'a' and <= 'z') or (>= '0' and <= '9');

    private static int CountRedundantCharacters(int length, IEnumerable<PatternMatch> patterns)
    {
        var redundant = new bool[length];
        foreach (PatternMatch match in patterns)
        {
            for (int k = match.Start + 1; k <= match.End; k++)
            {
                redundant[k] = true;
            }
        }

        return redundant.Count(r => r);
    }

    private int IndexOfCommon(string password)
    {
        for (int i = 0; i < _commonPasswords.Count; i++)
        {
            if (string.Equals(_commonPasswords[i], password, StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }

        return _commonPasswords.Count;
    }

    private static CharacterClass Classify(char c)
    {
        if (TurkishLetters.Contains(c)) return CharacterClass.TurkishLetter;
        if (c is >= 'a' and <= 'z') return CharacterClass.Lowercase;
        if (c is >= 'A' and <= 'Z') return CharacterClass.Uppercase;
        if (c is >= '0' and <= '9') return CharacterClass.Digit;
        if (c is >= ' ' and <= '~') return CharacterClass.Symbol;
        return CharacterClass.OtherUnicode;
    }

    private static List<string> BuildSuggestions(
        string password, CharacterClass classes, IReadOnlyList<PatternMatch> patterns, bool isCommon, StrengthLevel level)
    {
        var tips = new List<string>();

        if (password.Length == 0)
        {
            tips.Add("Şifre boş olamaz.");
            return tips;
        }

        if (isCommon)
        {
            tips.Add("Bu şifre en yaygın şifreler listesinde; saldırganlar ilk olarak bunları dener. Hemen değiştirin.");
        }

        if (password.Length < MinRecommendedLength)
        {
            tips.Add($"Şifreyi en az {MinRecommendedLength} karakter yapın; uzunluk, güvenliğe en çok katkı sağlayan etkendir.");
        }

        if (!classes.HasFlag(CharacterClass.Uppercase)) tips.Add("Büyük harf ekleyin (A-Z).");
        if (!classes.HasFlag(CharacterClass.Lowercase)) tips.Add("Küçük harf ekleyin (a-z).");
        if (!classes.HasFlag(CharacterClass.Digit)) tips.Add("Rakam ekleyin (0-9).");
        if (!classes.HasFlag(CharacterClass.Symbol)) tips.Add("Sembol ekleyin (ör. ! @ # % & *).");

        if (patterns.Any(p => p.Kind == PatternKind.Repeat))
            tips.Add("Aynı karakteri art arda tekrarlamayın (ör. \"aaa\", \"111\").");
        if (patterns.Any(p => p.Kind == PatternKind.Sequence))
            tips.Add("Ardışık karakterlerden kaçının (ör. \"abc\", \"123\", \"987\").");
        if (patterns.Any(p => p.Kind == PatternKind.KeyboardWalk))
            tips.Add("Klavye dizilimlerinden kaçının (ör. \"qwerty\", \"asdf\", \"1qaz\").");
        if (patterns.Any(p => p.Kind == PatternKind.CommonWord))
            tips.Add("Şifrenin içinde yaygın bir şifre geçiyor; sonuna rakam eklemek onu güvenli yapmaz.");

        if (level <= StrengthLevel.Fair && !isCommon)
            tips.Add("Hatırlaması kolay ve güçlü bir şifre için 'uret --kelime' ile kelime tabanlı parola deneyin.");

        if (tips.Count == 0)
            tips.Add("Harika! Bu şifreyi başka hiçbir hesapta tekrar kullanmayın ve bir şifre yöneticisinde saklayın.");

        return tips;
    }
}
