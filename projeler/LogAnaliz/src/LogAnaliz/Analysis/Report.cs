namespace LogAnaliz.Analysis;

public sealed record CountItem(string Key, long Count);

public sealed record SuspiciousItem(string Ip, string Reason, long Count, string Example);

/// <summary>
/// Final, serializable result of an analysis run.
/// </summary>
public sealed record Report
{
    public required string Source { get; init; }
    public long TotalLines { get; init; }
    public long MalformedLines { get; init; }
    public long TotalRequests { get; init; }
    public long UniqueIps { get; init; }
    public long TotalBytes { get; init; }
    public DateTimeOffset? FirstRequest { get; init; }
    public DateTimeOffset? LastRequest { get; init; }
    public required IReadOnlyList<CountItem> TopIps { get; init; }
    public required IReadOnlyList<CountItem> TopPaths { get; init; }
    public required IReadOnlyList<CountItem> TopUserAgents { get; init; }
    public required IReadOnlyDictionary<string, long> StatusClasses { get; init; }
    public required IReadOnlyList<CountItem> StatusCodes { get; init; }
    public required IReadOnlyList<long> RequestsPerHour { get; init; }
    public required IReadOnlyList<SuspiciousItem> Suspicious { get; init; }
}
