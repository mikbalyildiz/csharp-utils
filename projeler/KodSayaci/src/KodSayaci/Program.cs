using KodSayaci;

const string Usage = """
    Usage: KodSayaci [path] [--json | --markdown]

    Counts code, comment and blank lines per language under the given folder
    (default: the current directory).

    Options:
      --json        Print the result as JSON.
      --markdown    Print the result as a Markdown table.
      -h, --help    Show this help.
    """;

string? path = null;
string format = "table";

foreach (var arg in args)
{
    switch (arg)
    {
        case "-h" or "--help":
            Console.WriteLine(Usage);
            return 0;
        case "--json":
            format = "json";
            break;
        case "--markdown" or "--md":
            format = "markdown";
            break;
        default:
            if (arg.StartsWith('-') || path is not null)
            {
                Console.Error.WriteLine($"Unexpected argument: {arg}");
                Console.Error.WriteLine(Usage);
                return 2;
            }
            path = arg;
            break;
    }
}

path ??= Directory.GetCurrentDirectory();
if (!Directory.Exists(path))
{
    Console.Error.WriteLine($"Directory not found: {path}");
    return 1;
}

var stats = Scanner.Scan(path);
Console.Write(format switch
{
    "json" => ReportFormatter.Json(stats) + Environment.NewLine,
    "markdown" => ReportFormatter.Markdown(stats),
    _ => ReportFormatter.Table(stats),
});
return 0;
