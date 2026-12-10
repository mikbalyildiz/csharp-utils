using System.Net;
using System.Text.RegularExpressions;

namespace LogAnaliz.Analysis;

/// <summary>
/// Classifies request paths that look like vulnerability scans or injection attempts.
/// </summary>
public static partial class SuspiciousDetector
{
    private static readonly string[] ProbePaths =
    {
        "/wp-login.php", "/wp-admin", "/xmlrpc.php", "/.env", "/.git", "/phpmyadmin",
        "/admin.php", "/config.php", "/.htaccess", "/.aws", "/server-status", "/cgi-bin/",
        "/vendor/phpunit", "/etc/passwd", "/shell", "/boaform",
    };

    [GeneratedRegex(
        @"(union(\s|\+)+(all(\s|\+)+)?select|'\s*or\s*'?\d*'?\s*=|\bor\s+1\s*=\s*1|sleep\s*\(|benchmark\s*\(|information_schema|';\s*--|--\s*$|\bdrop\s+table\b|0x[0-9a-f]{8,})",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SqlInjectionPattern();

    public static bool IsProbePath(string path)
    {
        var decoded = Decode(path);
        return ProbePaths.Any(p => decoded.Contains(p, StringComparison.OrdinalIgnoreCase));
    }

    public static bool IsSqlInjection(string path)
    {
        return SqlInjectionPattern().IsMatch(Decode(path));
    }

    private static string Decode(string path)
    {
        try
        {
            return WebUtility.UrlDecode(path) ?? path;
        }
        catch (ArgumentException)
        {
            return path;
        }
    }
}
