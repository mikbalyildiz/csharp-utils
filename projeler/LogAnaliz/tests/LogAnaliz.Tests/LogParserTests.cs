using LogAnaliz.Parsing;

namespace LogAnaliz.Tests;

public class LogParserTests
{
    private const string Valid =
        "203.0.113.10 - alice [14/May/2024:10:31:10 +0300] \"GET /urunler?id=5 HTTP/1.1\" 200 23519 \"https://example.com/\" \"Mozilla/5.0 (X11; Linux x86_64)\"";

    [Fact]
    public void Parses_combined_format_line()
    {
        Assert.True(LogParser.TryParse(Valid, out var e));
        Assert.NotNull(e);
        Assert.Equal("203.0.113.10", e!.Ip);
        Assert.Equal("alice", e.User);
        Assert.Equal(new DateTimeOffset(2024, 5, 14, 10, 31, 10, TimeSpan.FromHours(3)), e.Timestamp);
        Assert.Equal("GET", e.Method);
        Assert.Equal("/urunler?id=5", e.Path);
        Assert.Equal("HTTP/1.1", e.Protocol);
        Assert.Equal(200, e.Status);
        Assert.Equal(23519, e.Bytes);
        Assert.Equal("https://example.com/", e.Referer);
        Assert.Equal("Mozilla/5.0 (X11; Linux x86_64)", e.UserAgent);
    }

    [Fact]
    public void Parses_common_format_without_referer_and_agent()
    {
        var line = "10.0.0.1 - - [01/Jan/2024:00:00:00 -0500] \"POST /api HTTP/1.0\" 201 -";
        Assert.True(LogParser.TryParse(line, out var e));
        Assert.Equal(0, e!.Bytes);
        Assert.Equal("-", e.UserAgent);
        Assert.Equal(TimeSpan.FromHours(-5), e.Timestamp.Offset);
    }

    [Fact]
    public void Handles_escaped_quotes_and_garbage_request()
    {
        var line = "10.0.0.2 - - [01/Jan/2024:00:00:00 +0000] \"\\x16\\x03\\x01\" 400 150 \"-\" \"say \\\"hi\\\"\"";
        Assert.True(LogParser.TryParse(line, out var e));
        Assert.Equal(400, e!.Status);
        Assert.Equal("-", e.Path);
        Assert.Equal("say \\\"hi\\\"", e.UserAgent);
    }

    [Fact]
    public void Parses_ipv6_address()
    {
        var line = "2001:db8::1 - - [01/Jan/2024:12:00:00 +0000] \"GET / HTTP/2.0\" 200 10 \"-\" \"curl/8.0\"";
        Assert.True(LogParser.TryParse(line, out var e));
        Assert.Equal("2001:db8::1", e!.Ip);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    [InlineData("this line is not a valid access log entry")]
    [InlineData("10.0.0.1 - - [not a date] \"GET / HTTP/1.1\" 200 10")]
    [InlineData("10.0.0.1 - - [32/Foo/2024:00:00:00 +0000] \"GET / HTTP/1.1\" 200 10")]
    [InlineData("10.0.0.1 - - [01/Jan/2024:00:00:00 +0000] \"GET / HTTP/1.1\" abc 10")]
    [InlineData("10.0.0.1 - - [01/Jan/2024:00:00:00 +0000] GET / HTTP/1.1 200 10")]
    public void Rejects_malformed_lines(string? line)
    {
        Assert.False(LogParser.TryParse(line, out var e));
        Assert.Null(e);
    }
}
