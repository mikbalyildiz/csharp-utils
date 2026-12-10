namespace Butce.Cli;

/// <summary>Writes text with optional console colors; colors are skipped when output is redirected.</summary>
public sealed class Output
{
    private readonly TextWriter _writer;
    private readonly bool _useColor;

    public Output(TextWriter writer, bool useColor)
    {
        _writer = writer;
        _useColor = useColor;
    }

    public static Output ForConsole() =>
        new(Console.Out, !Console.IsOutputRedirected && Environment.GetEnvironmentVariable("NO_COLOR") is null);

    public void Write(string text, ConsoleColor? color = null)
    {
        if (_useColor && color is { } c)
        {
            var previous = Console.ForegroundColor;
            Console.ForegroundColor = c;
            _writer.Write(text);
            Console.ForegroundColor = previous;
        }
        else
        {
            _writer.Write(text);
        }
    }

    public void Line(string text = "", ConsoleColor? color = null)
    {
        Write(text, color);
        _writer.WriteLine();
    }

    public void Success(string text) => Line(text, ConsoleColor.Green);
    public void Warning(string text) => Line(text, ConsoleColor.Yellow);
    public void Error(string text) => Line(text, ConsoleColor.Red);
}
