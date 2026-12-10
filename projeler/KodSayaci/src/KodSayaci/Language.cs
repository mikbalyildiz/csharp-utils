namespace KodSayaci;

/// <summary>
/// Describes how a language writes comments and string literals.
/// </summary>
public sealed record Language(
    string Name,
    string[] LineComments,
    (string Start, string End)[] BlockComments,
    char[] StringQuotes)
{
    private static readonly char[] CQuotes = { '"', '\'' };
    private static readonly char[] ScriptQuotes = { '"', '\'', '`' };
    private static readonly (string, string)[] CBlock = { ("/*", "*/") };
    private static readonly (string, string)[] NoBlock = Array.Empty<(string, string)>();
    private static readonly (string, string)[] XmlBlock = { ("<!--", "-->") };

    private static Language CLike(string name, char[]? quotes = null) =>
        new(name, new[] { "//" }, CBlock, quotes ?? CQuotes);

    private static Language Hash(string name) =>
        new(name, new[] { "#" }, NoBlock, CQuotes);

    private static Language Markup(string name) =>
        new(name, Array.Empty<string>(), XmlBlock, Array.Empty<char>());

    /// <summary>
    /// Maps a lower-case file extension (with the leading dot) to its language.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, Language> ByExtension = BuildTable();

    private static Dictionary<string, Language> BuildTable()
    {
        var table = new Dictionary<string, Language>(StringComparer.OrdinalIgnoreCase);

        void Add(Language language, params string[] extensions)
        {
            foreach (var extension in extensions)
                table[extension] = language;
        }

        Add(CLike("C#"), ".cs");
        Add(CLike("C"), ".c", ".h");
        Add(CLike("C++"), ".cpp", ".cc", ".cxx", ".hpp", ".hh");
        Add(CLike("Java"), ".java");
        Add(CLike("JavaScript", ScriptQuotes), ".js", ".mjs", ".cjs", ".jsx");
        Add(CLike("TypeScript", ScriptQuotes), ".ts", ".tsx");
        Add(CLike("Go", ScriptQuotes), ".go");
        Add(CLike("Rust"), ".rs");
        Add(CLike("Kotlin"), ".kt", ".kts");
        Add(CLike("Swift"), ".swift");
        Add(CLike("Dart"), ".dart");
        Add(CLike("Scala"), ".scala");
        Add(CLike("PHP"), ".php");
        Add(new Language("CSS", Array.Empty<string>(), CBlock, CQuotes), ".css");
        Add(CLike("SCSS"), ".scss");
        Add(Hash("Python"), ".py");
        Add(Hash("Shell"), ".sh", ".bash", ".zsh");
        Add(Hash("Ruby"), ".rb");
        Add(Hash("Perl"), ".pl", ".pm");
        Add(Hash("R"), ".r");
        Add(Hash("YAML"), ".yml", ".yaml");
        Add(Hash("TOML"), ".toml");
        Add(Hash("PowerShell"), ".ps1");
        Add(new Language("SQL", new[] { "--" }, CBlock, new[] { '\'' }), ".sql");
        Add(new Language("Lua", new[] { "--" }, new[] { ("--[[", "]]") }, CQuotes), ".lua");
        Add(Markup("HTML"), ".html", ".htm");
        Add(Markup("XML"), ".xml", ".csproj", ".props", ".targets", ".xaml", ".svg");
        Add(new Language("Markdown", Array.Empty<string>(), XmlBlock, Array.Empty<char>()), ".md");
        Add(new Language("JSON", Array.Empty<string>(), NoBlock, new[] { '"' }), ".json");

        return table;
    }

    /// <summary>
    /// Returns the language for a path, or <c>null</c> when the extension is unknown.
    /// </summary>
    public static Language? FromPath(string path)
    {
        var extension = Path.GetExtension(path);
        return extension.Length > 0 && ByExtension.TryGetValue(extension, out var language) ? language : null;
    }
}
