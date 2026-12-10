namespace KodSayaci;

/// <summary>
/// Line totals for a single file or an aggregate of files.
/// </summary>
public readonly record struct LineCounts(int Code, int Comment, int Blank)
{
    public int Total => Code + Comment + Blank;

    public static LineCounts operator +(LineCounts a, LineCounts b) =>
        new(a.Code + b.Code, a.Comment + b.Comment, a.Blank + b.Blank);
}

/// <summary>
/// Classifies each line of a source text as code, comment or blank.
/// </summary>
/// <remarks>
/// A line that contains any code outside of comments counts as code, even when it
/// also carries a trailing comment. Block comments may span several lines; string
/// literals are assumed to close on the line they open, which holds for the vast
/// majority of real code and keeps the scanner simple.
/// </remarks>
public static class LineCounter
{
    public static LineCounts Count(string text, Language language)
    {
        using var reader = new StringReader(text);
        return Count(reader, language);
    }

    public static LineCounts Count(TextReader reader, Language language)
    {
        int code = 0, comment = 0, blank = 0;
        string? openBlockEnd = null;

        string? line;
        while ((line = reader.ReadLine()) is not null)
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                blank++;
                continue;
            }

            var (hasCode, hasComment) = ScanLine(line, language, ref openBlockEnd);
            if (hasCode)
                code++;
            else if (hasComment)
                comment++;
            else
                blank++;
        }

        return new LineCounts(code, comment, blank);
    }

    private static (bool HasCode, bool HasComment) ScanLine(string line, Language language, ref string? openBlockEnd)
    {
        bool hasCode = false, hasComment = false;
        char? openQuote = null;
        int i = 0;

        while (i < line.Length)
        {
            if (openBlockEnd is not null)
            {
                hasComment = true;
                int end = line.IndexOf(openBlockEnd, i, StringComparison.Ordinal);
                if (end < 0)
                    return (hasCode, hasComment);

                i = end + openBlockEnd.Length;
                openBlockEnd = null;
                continue;
            }

            char c = line[i];

            if (openQuote is not null)
            {
                if (c == '\\')
                    i += 2;
                else
                {
                    if (c == openQuote)
                        openQuote = null;
                    i++;
                }
                continue;
            }

            // Block openers are checked first so that Lua's "--[[" wins over "--".
            var block = MatchBlockStart(line, i, language);
            if (block is not null)
            {
                hasComment = true;
                openBlockEnd = block.Value.End;
                i += block.Value.Start.Length;
                continue;
            }

            if (StartsWithAny(line, i, language.LineComments))
                return (hasCode, true);

            if (Array.IndexOf(language.StringQuotes, c) >= 0)
            {
                hasCode = true;
                openQuote = c;
            }
            else if (!char.IsWhiteSpace(c))
            {
                hasCode = true;
            }

            i++;
        }

        return (hasCode, hasComment);
    }

    private static (string Start, string End)? MatchBlockStart(string line, int index, Language language)
    {
        foreach (var block in language.BlockComments)
        {
            if (line.AsSpan(index).StartsWith(block.Start, StringComparison.Ordinal))
                return block;
        }
        return null;
    }

    private static bool StartsWithAny(string line, int index, string[] markers)
    {
        foreach (var marker in markers)
        {
            if (line.AsSpan(index).StartsWith(marker, StringComparison.Ordinal))
                return true;
        }
        return false;
    }
}
