using System.IO.Compression;
using System.Text;

namespace LogAnaliz.Parsing;

/// <summary>
/// Streams lines from plain text or gzip-compressed log files.
/// </summary>
public static class LogReader
{
    public static IEnumerable<string> ReadLines(string path)
    {
        using var file = File.OpenRead(path);
        Stream stream = path.EndsWith(".gz", StringComparison.OrdinalIgnoreCase)
            ? new GZipStream(file, CompressionMode.Decompress)
            : file;

        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, bufferSize: 64 * 1024);
        string? line;
        while ((line = reader.ReadLine()) is not null)
        {
            yield return line;
        }
    }
}
