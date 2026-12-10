using SifreAraci.Cli;

namespace SifreAraci.Tests;

public class CliTests
{
    private static readonly ArgumentParser Parser = new(
        new[] { "uzunluk", "adet" },
        new Dictionary<string, string> { ["u"] = "uzunluk" });

    [Fact]
    public void Parse_EmptyArgsShowsHelp()
    {
        Assert.Equal("yardim", Parser.Parse(Array.Empty<string>()).Command);
    }

    [Fact]
    public void Parse_HandlesValuesFlagsAndAliases()
    {
        ParsedArguments parsed = Parser.Parse(new[] { "uret", "-u", "20", "--adet=3", "--rakamsiz", "x" });
        Assert.Equal("uret", parsed.Command);
        Assert.Equal("20", parsed.GetValue("uzunluk"));
        Assert.Equal("3", parsed.GetValue("adet"));
        Assert.True(parsed.HasFlag("rakamsiz"));
        Assert.Equal(new[] { "x" }, parsed.Positionals);
    }

    [Fact]
    public void Parse_DoubleDashEndsOptions()
    {
        ParsedArguments parsed = Parser.Parse(new[] { "kontrol", "--", "--gizli" });
        Assert.Equal(new[] { "--gizli" }, parsed.Positionals);
    }

    [Fact]
    public void Parse_MissingValueThrows()
    {
        Assert.Throws<UsageException>(() => Parser.Parse(new[] { "uret", "--uzunluk" }));
    }

    [Fact]
    public void GetInt_ValidatesRange()
    {
        ParsedArguments parsed = Parser.Parse(new[] { "uret", "--uzunluk", "1000" });
        Assert.Throws<UsageException>(() => parsed.GetInt("uzunluk", 16, 4, 256));
    }

    [Theory]
    [InlineData(0.5, "anında")]
    [InlineData(30, "30 saniye")]
    [InlineData(7200, "2 saat")]
    [InlineData(86400 * 3, "3 gün")]
    [InlineData(31_557_600 * 5000.0, "5 bin yıl")]
    [InlineData(1e30, "evrenin yaşından çok daha uzun")]
    public void Duration_IsFormattedInTurkish(double seconds, string expected)
    {
        Assert.Equal(expected, Formatting.Duration(seconds));
    }

    private static (int Code, string Output, string Error) Run(params string[] args)
    {
        var output = new StringWriter();
        var error = new StringWriter();
        var runner = new CommandRunner(new ConsoleOutput(output, false), new ConsoleOutput(error, false), () => null);
        int code = runner.Run(args);
        return (code, output.ToString(), error.ToString());
    }

    [Fact]
    public void Runner_GeneratesRequestedCount()
    {
        (int code, string output, _) = Run("uret", "-u", "12", "-a", "3");
        Assert.Equal(0, code);
        string[] lines = output.Split(Environment.NewLine);

        // Line 0 is the heading, followed by one generated password per line.
        Assert.StartsWith("Rastgele şifre", lines[0]);
        Assert.All(lines[1..4], l => Assert.Equal(14, l.Length));
        Assert.Contains("Karakter havuzu:", lines[4]);
    }

    [Fact]
    public void Runner_ChecksPassword()
    {
        (int code, string output, _) = Run("kontrol", "qwerty");
        Assert.Equal(0, code);
        Assert.Contains("Çok zayıf", output);
        Assert.Contains("EVET", output);
    }

    [Fact]
    public void Runner_HashesText()
    {
        (int code, string output, _) = Run("hash", "abc", "-i", "1000");
        Assert.Equal(0, code);
        Assert.Contains("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad", output);
        Assert.Contains("pbkdf2-sha256$1000$", output);
    }

    [Theory]
    [InlineData("bilinmeyen")]
    [InlineData("kontrol")]
    [InlineData("hash")]
    public void Runner_ReportsUsageErrors(string command)
    {
        (int code, _, string error) = Run(command);
        Assert.Equal(CommandRunner.ExitUsage, code);
        Assert.StartsWith("Hata:", error);
    }

    [Fact]
    public void Runner_PrintsHelp()
    {
        (int code, string output, _) = Run("yardim");
        Assert.Equal(0, code);
        Assert.Contains("Komutlar:", output);
    }
}
