using System.Globalization;
using System.Text.RegularExpressions;

namespace LogAnaliz.Parsing;

/// <summary>
/// Parses Nginx/Apache access log lines in combined (or common) log format.
/// </summary>
public static partial class LogParser
{
    // ip ident user [time] "request" status bytes ["referer" "user-agent"]
    [GeneratedRegex(
        "^(?<ip>\\S+) \\S+ (?<user>\\S+) \\[(?<time>[^\\]]+)\\] \"(?<req>(?:[^\"\\\\]|\\\\.)*)\" (?<status>\\d{3}) (?<bytes>\\d+|-)(?: \"(?<ref>(?:[^\"\\\\]|\\\\.)*)\" \"(?<ua>(?:[^\"\\\\]|\\\\.)*)\")?",
        RegexOptions.CultureInvariant)]
    private static partial Regex LinePattern();

    private const string TimeFormat = "dd/MMM/yyyy:HH:mm:ss zzz";

    /// <summary>
    /// Tries to parse a single log line. Returns false for malformed input.
    /// </summary>
    public static bool TryParse(string? line, out LogEntry? entry)
    {
        entry = null;
        if (string.IsNullOrWhiteSpace(line))
        {
            return false;
        }

        var match = LinePattern().Match(line);
        if (!match.Success)
        {
            return false;
        }

        if (!TryParseTimestamp(match.Groups["time"].Value, out var timestamp))
        {
            return false;
        }

        // The request line is usually "METHOD /path HTTP/x.y", but malformed
        // clients may send garbage; keep whatever is available.
        var request = match.Groups["req"].Value;
        var parts = request.Split(' ', 3, StringSplitOptions.RemoveEmptyEntries);
        string method = parts.Length > 0 ? parts[0] : "-";
        string path = parts.Length > 1 ? parts[1] : "-";
        string protocol = parts.Length > 2 ? parts[2] : "-";

        var bytesText = match.Groups["bytes"].Value;
        long bytes = bytesText == "-" ? 0 : long.Parse(bytesText, CultureInfo.InvariantCulture);

        entry = new LogEntry(
            Ip: match.Groups["ip"].Value,
            User: match.Groups["user"].Value,
            Timestamp: timestamp,
            Method: method,
            Path: path,
            Protocol: protocol,
            Status: int.Parse(match.Groups["status"].Value, CultureInfo.InvariantCulture),
            Bytes: bytes,
            Referer: match.Groups["ref"].Success ? match.Groups["ref"].Value : "-",
            UserAgent: match.Groups["ua"].Success ? match.Groups["ua"].Value : "-");
        return true;
    }

    /// <summary>
    /// Parses timestamps such as "10/Oct/2023:13:55:36 +0300".
    /// </summary>
    public static bool TryParseTimestamp(string text, out DateTimeOffset value)
    {
        // .NET expects the offset as +03:00, log files use +0300.
        if (text.Length >= 5)
        {
            var offset = text[^5..];
            if ((offset[0] == '+' || offset[0] == '-') && offset.Skip(1).All(char.IsDigit))
            {
                text = string.Concat(text.AsSpan(0, text.Length - 2), ":", text.AsSpan(text.Length - 2));
            }
        }

        return DateTimeOffset.TryParseExact(
            text, TimeFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out value);
    }
}
