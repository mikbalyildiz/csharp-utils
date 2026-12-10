using LogAnaliz.Analysis;

namespace LogAnaliz.Tests;

public class SuspiciousDetectionTests
{
    [Theory]
    [InlineData("/wp-login.php")]
    [InlineData("/.env")]
    [InlineData("/.git/config")]
    [InlineData("/%2Eenv")]
    [InlineData("/phpmyadmin/index.php")]
    public void Detects_probe_paths(string path) => Assert.True(SuspiciousDetector.IsProbePath(path));

    [Theory]
    [InlineData("/urunler?id=1%27%20UNION%20SELECT%20username,password%20FROM%20users--")]
    [InlineData("/login?user=admin' OR '1'='1")]
    [InlineData("/search?q=1 or 1=1")]
    [InlineData("/item?id=1;SELECT+SLEEP(5)")]
    [InlineData("/x?q=select+*+from+information_schema.tables")]
    public void Detects_sql_injection(string path) => Assert.True(SuspiciousDetector.IsSqlInjection(path));

    [Theory]
    [InlineData("/")]
    [InlineData("/urunler/42")]
    [InlineData("/api/v1/products?page=2&sort=price")]
    [InlineData("/blog/union-of-orders-selection")]
    [InlineData("/environment")]
    public void Ignores_normal_paths(string path)
    {
        Assert.False(SuspiciousDetector.IsSqlInjection(path));
        Assert.False(SuspiciousDetector.IsProbePath(path));
    }

    [Fact]
    public void Flags_ip_with_many_404s_only_above_threshold()
    {
        var analyzer = new LogAnalyzer(notFoundThreshold: 5);
        for (var i = 0; i < 5; i++)
            analyzer.AddLine($"9.9.9.9 - - [01/Jan/2024:00:00:0{i} +0000] \"GET /p{i} HTTP/1.1\" 404 10 \"-\" \"x\"");
        for (var i = 0; i < 4; i++)
            analyzer.AddLine($"8.8.8.8 - - [01/Jan/2024:00:00:0{i} +0000] \"GET /q{i} HTTP/1.1\" 404 10 \"-\" \"x\"");

        var report = analyzer.BuildReport("t");
        var item = Assert.Single(report.Suspicious);
        Assert.Equal("9.9.9.9", item.Ip);
        Assert.Equal(5, item.Count);
    }

    [Fact]
    public void Reports_probe_and_injection_per_ip()
    {
        var analyzer = new LogAnalyzer();
        analyzer.AddLine("7.7.7.7 - - [01/Jan/2024:00:00:00 +0000] \"GET /.env HTTP/1.1\" 404 10 \"-\" \"x\"");
        analyzer.AddLine("7.7.7.7 - - [01/Jan/2024:00:00:01 +0000] \"GET /wp-login.php HTTP/1.1\" 404 10 \"-\" \"x\"");
        analyzer.AddLine("6.6.6.6 - - [01/Jan/2024:00:00:02 +0000] \"GET /a?id=1%20UNION%20SELECT%201 HTTP/1.1\" 500 10 \"-\" \"x\"");

        var report = analyzer.BuildReport("t");
        Assert.Contains(report.Suspicious, s => s.Ip == "7.7.7.7" && s.Reason == "Sensitive path probe" && s.Count == 2 && s.Example == "/.env");
        Assert.Contains(report.Suspicious, s => s.Ip == "6.6.6.6" && s.Reason == "SQL injection pattern");
    }
}
