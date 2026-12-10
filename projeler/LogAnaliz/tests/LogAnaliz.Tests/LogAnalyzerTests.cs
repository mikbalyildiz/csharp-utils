using LogAnaliz.Analysis;

namespace LogAnaliz.Tests;

public class LogAnalyzerTests
{
    private static string Line(string ip, string time, string path, int status, int bytes = 100, string ua = "ua") =>
        $"{ip} - - [{time} +0000] \"GET {path} HTTP/1.1\" {status} {bytes} \"-\" \"{ua}\"";

    private static Report Analyze(IEnumerable<string> lines, AnalysisFilter? filter = null, int top = 10, int threshold = 10)
    {
        var analyzer = new LogAnalyzer(filter, threshold);
        foreach (var line in lines) analyzer.AddLine(line);
        return analyzer.BuildReport("test", top);
    }

    private static readonly string[] Sample =
    {
        Line("1.1.1.1", "01/Jan/2024:10:00:00", "/", 200, 1000, "chrome"),
        Line("1.1.1.1", "01/Jan/2024:10:30:00", "/a?x=1", 200, 500, "chrome"),
        Line("2.2.2.2", "01/Jan/2024:11:00:00", "/a?x=2", 301, 0, "firefox"),
        Line("3.3.3.3", "02/Jan/2024:23:59:59", "/missing", 404, 50, "curl"),
        Line("1.1.1.1", "02/Jan/2024:10:00:00", "/", 503, 10, "chrome"),
        "garbage",
    };

    [Fact]
    public void Computes_totals()
    {
        var r = Analyze(Sample);
        Assert.Equal(6, r.TotalLines);
        Assert.Equal(1, r.MalformedLines);
        Assert.Equal(5, r.TotalRequests);
        Assert.Equal(3, r.UniqueIps);
        Assert.Equal(1560, r.TotalBytes);
    }

    [Fact]
    public void Ranks_top_ips_paths_and_agents()
    {
        var r = Analyze(Sample, top: 2);
        Assert.Equal(new[] { new CountItem("1.1.1.1", 3), new CountItem("2.2.2.2", 1) }, r.TopIps);
        // Query strings are ignored when grouping paths.
        Assert.Equal("/", r.TopPaths[0].Key);
        Assert.Equal(new CountItem("/a", 2), r.TopPaths[1]);
        Assert.Equal(new CountItem("chrome", 3), r.TopUserAgents[0]);
    }

    [Fact]
    public void Groups_status_classes_and_hours()
    {
        var r = Analyze(Sample);
        Assert.Equal(2, r.StatusClasses["2xx"]);
        Assert.Equal(1, r.StatusClasses["3xx"]);
        Assert.Equal(1, r.StatusClasses["4xx"]);
        Assert.Equal(1, r.StatusClasses["5xx"]);
        Assert.Equal(3, r.RequestsPerHour[10]);
        Assert.Equal(1, r.RequestsPerHour[11]);
        Assert.Equal(1, r.RequestsPerHour[23]);
        Assert.Equal(5, r.RequestsPerHour.Sum());
    }

    [Fact]
    public void Filters_by_status()
    {
        var r = Analyze(Sample, new AnalysisFilter(Status: 200));
        Assert.Equal(2, r.TotalRequests);
        Assert.Equal(1, r.UniqueIps);
    }

    [Fact]
    public void Filters_by_date_range()
    {
        var (from, to) = Cli.Options.ParseRange("2024-01-02..2024-01-02");
        var r = Analyze(Sample, new AnalysisFilter(from, to));
        Assert.Equal(2, r.TotalRequests);
    }

    [Fact]
    public void Empty_input_produces_empty_report()
    {
        var r = Analyze(Array.Empty<string>());
        Assert.Equal(0, r.TotalRequests);
        Assert.Empty(r.TopIps);
        Assert.Null(r.FirstRequest);
    }
}
