namespace LogAnaliz.Parsing;

/// <summary>
/// A single parsed access log record in combined log format.
/// </summary>
public sealed record LogEntry(
    string Ip,
    string User,
    DateTimeOffset Timestamp,
    string Method,
    string Path,
    string Protocol,
    int Status,
    long Bytes,
    string Referer,
    string UserAgent);
