using System.IO.Compression;
using LogAnaliz.Cli;
using LogAnaliz.Parsing;

namespace LogAnaliz.Tests;

public class ReaderAndOptionsTests
{
    [Fact]
    public void Reads_gzip_files()
    {
        var path = Path.Combine(Path.GetTempPath(), $"loganaliz-{Guid.NewGuid():N}.log.gz");
        try
        {
            using (var gz = new GZipStream(File.Create(path), CompressionLevel.Fastest))
            using (var writer = new StreamWriter(gz))
            {
                writer.WriteLine("line one");
                writer.WriteLine("line two");
            }

            Assert.Equal(new[] { "line one", "line two" }, LogReader.ReadLines(path).ToArray());
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Parses_all_options()
    {
        var o = Options.Parse(new[] { "a.log", "--ilk", "5", "--durum", "404", "--json", "--html", "r.html",
            "--tarih-aralik", "2024-05-14..2024-05-15T12:00" });
        Assert.Equal(new[] { "a.log" }, o.Files);
        Assert.Equal(5, o.Top);
        Assert.Equal(404, o.Status);
        Assert.True(o.Json);
        Assert.Equal("r.html", o.HtmlPath);
        Assert.Equal(new DateTimeOffset(2024, 5, 14, 0, 0, 0, TimeSpan.Zero), o.From);
        Assert.Equal(new DateTimeOffset(2024, 5, 15, 12, 0, 0, TimeSpan.Zero), o.To);
    }

    [Theory]
    [InlineData("--ilk", "0")]
    [InlineData("--ilk", "abc")]
    [InlineData("--tarih-aralik", "2024-05-14")]
    [InlineData("--tarih-aralik", "2024-05-15..2024-05-14")]
    [InlineData("--bilinmeyen", "x")]
    public void Rejects_invalid_options(string name, string value)
    {
        Assert.Throws<ArgumentException>(() => Options.Parse(new[] { "a.log", name, value }));
    }

    [Fact]
    public void Sample_generator_is_deterministic_and_mostly_valid()
    {
        var first = SampleGenerator.Generate().ToList();
        Assert.Equal(first, SampleGenerator.Generate().ToList());
        Assert.Equal(300, first.Count);
        Assert.True(first.Count(l => LogParser.TryParse(l, out _)) >= 290);
    }
}
