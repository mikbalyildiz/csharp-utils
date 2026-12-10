using LogAnaliz.Parsing;

namespace LogAnaliz.Analysis;

/// <summary>
/// Filters applied to entries before they are aggregated.
/// </summary>
public sealed record AnalysisFilter(DateTimeOffset? From = null, DateTimeOffset? To = null, int? Status = null)
{
    public bool Matches(LogEntry entry)
    {
        if (From is { } from && entry.Timestamp < from) return false;
        if (To is { } to && entry.Timestamp > to) return false;
        if (Status is { } status && entry.Status != status) return false;
        return true;
    }
}

/// <summary>
/// Incrementally aggregates log entries; memory use grows with distinct keys, not with line count.
/// </summary>
public sealed class LogAnalyzer
{
    private readonly AnalysisFilter _filter;
    private readonly int _notFoundThreshold;

    private readonly Dictionary<string, long> _ips = new(StringComparer.Ordinal);
    private readonly Dictionary<string, long> _paths = new(StringComparer.Ordinal);
    private readonly Dictionary<string, long> _agents = new(StringComparer.Ordinal);
    private readonly Dictionary<int, long> _statuses = new();
    private readonly Dictionary<string, long> _notFoundByIp = new(StringComparer.Ordinal);
    private readonly Dictionary<(string Ip, string Reason), (long Count, string Example)> _flags = new();
    private readonly long[] _hours = new long[24];

    private long _totalLines;
    private long _malformed;
    private long _requests;
    private long _bytes;
    private DateTimeOffset? _first;
    private DateTimeOffset? _last;

    public LogAnalyzer(AnalysisFilter? filter = null, int notFoundThreshold = 10)
    {
        _filter = filter ?? new AnalysisFilter();
        _notFoundThreshold = notFoundThreshold;
    }

    public void AddLine(string line)
    {
        _totalLines++;
        if (!LogParser.TryParse(line, out var entry) || entry is null)
        {
            _malformed++;
            return;
        }

        Add(entry);
    }

    public void Add(LogEntry entry)
    {
        if (!_filter.Matches(entry))
        {
            return;
        }

        _requests++;
        _bytes += entry.Bytes;
        Increment(_ips, entry.Ip);
        Increment(_paths, StripQuery(entry.Path));
        Increment(_agents, entry.UserAgent);
        _statuses[entry.Status] = _statuses.GetValueOrDefault(entry.Status) + 1;
        _hours[entry.Timestamp.Hour]++;

        if (_first is null || entry.Timestamp < _first) _first = entry.Timestamp;
        if (_last is null || entry.Timestamp > _last) _last = entry.Timestamp;

        if (entry.Status == 404)
        {
            Increment(_notFoundByIp, entry.Ip);
        }

        if (SuspiciousDetector.IsSqlInjection(entry.Path))
        {
            Flag(entry.Ip, "SQL injection pattern", entry.Path);
        }
        else if (SuspiciousDetector.IsProbePath(entry.Path))
        {
            Flag(entry.Ip, "Sensitive path probe", entry.Path);
        }
    }

    public Report BuildReport(string source, int top = 10)
    {
        var suspicious = _flags
            .Select(f => new SuspiciousItem(f.Key.Ip, f.Key.Reason, f.Value.Count, f.Value.Example))
            .Concat(_notFoundByIp
                .Where(kv => kv.Value >= _notFoundThreshold)
                .Select(kv => new SuspiciousItem(kv.Key, "Excessive 404 responses", kv.Value, "-")))
            .OrderByDescending(s => s.Count)
            .ThenBy(s => s.Ip, StringComparer.Ordinal)
            .ToList();

        var classes = new Dictionary<string, long> { ["1xx"] = 0, ["2xx"] = 0, ["3xx"] = 0, ["4xx"] = 0, ["5xx"] = 0 };
        foreach (var (code, count) in _statuses)
        {
            var key = $"{code / 100}xx";
            classes[key] = classes.GetValueOrDefault(key) + count;
        }

        return new Report
        {
            Source = source,
            TotalLines = _totalLines,
            MalformedLines = _malformed,
            TotalRequests = _requests,
            UniqueIps = _ips.Count,
            TotalBytes = _bytes,
            FirstRequest = _first,
            LastRequest = _last,
            TopIps = Top(_ips, top),
            TopPaths = Top(_paths, top),
            TopUserAgents = Top(_agents, top),
            StatusClasses = classes,
            StatusCodes = _statuses
                .OrderBy(kv => kv.Key)
                .Select(kv => new CountItem(kv.Key.ToString(), kv.Value))
                .ToList(),
            RequestsPerHour = _hours.ToArray(),
            Suspicious = suspicious,
        };
    }

    private void Flag(string ip, string reason, string path)
    {
        var key = (ip, reason);
        _flags[key] = _flags.TryGetValue(key, out var existing)
            ? (existing.Count + 1, existing.Example)
            : (1, path);
    }

    private static void Increment(Dictionary<string, long> map, string key)
    {
        map[key] = map.GetValueOrDefault(key) + 1;
    }

    private static string StripQuery(string path)
    {
        var index = path.IndexOf('?');
        return index >= 0 ? path[..index] : path;
    }

    private static List<CountItem> Top(Dictionary<string, long> map, int count) =>
        map.OrderByDescending(kv => kv.Value)
            .ThenBy(kv => kv.Key, StringComparer.Ordinal)
            .Take(count)
            .Select(kv => new CountItem(kv.Key, kv.Value))
            .ToList();
}
