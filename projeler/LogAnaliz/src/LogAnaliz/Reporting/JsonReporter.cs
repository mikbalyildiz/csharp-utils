using System.Text.Json;
using LogAnaliz.Analysis;

namespace LogAnaliz.Reporting;

public static class JsonReporter
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    public static string Render(Report report) => JsonSerializer.Serialize(report, Options);
}
