namespace SifreAraci.Cli;

/// <summary>
/// Writes text with optional colors. Colors are disabled automatically when
/// output is redirected or the NO_COLOR environment variable is set.
/// </summary>
public sealed class ConsoleOutput
{
    private readonly TextWriter _writer;
    private readonly bool _useColor;

    public ConsoleOutput(TextWriter writer, bool useColor)
    {
        _writer = writer;
        _useColor = useColor;
    }

    public static ConsoleOutput ForConsole()
    {
        bool color = !Console.IsOutputRedirected
            && string.IsNullOrEmpty(Environment.GetEnvironmentVariable("NO_COLOR"));
        return new ConsoleOutput(Console.Out, color);
    }

    public void Write(string text, ConsoleColor? color = null)
    {
        if (_useColor && color is { } c)
        {
            ConsoleColor previous = Console.ForegroundColor;
            Console.ForegroundColor = c;
            _writer.Write(text);
            Console.ForegroundColor = previous;
        }
        else
        {
            _writer.Write(text);
        }
    }

    public void WriteLine(string text = "", ConsoleColor? color = null)
    {
        Write(text, color);
        _writer.WriteLine();
    }

    public void Heading(string text) => WriteLine(text, ConsoleColor.Cyan);

    /// <summary>Writes an aligned "label: value" line.</summary>
    public void Field(string label, string value, ConsoleColor? valueColor = null)
    {
        Write($"  {label,-22}", ConsoleColor.DarkGray);
        WriteLine(value, valueColor);
    }
}
