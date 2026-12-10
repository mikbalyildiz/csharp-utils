using LogAnaliz.Analysis;
using LogAnaliz.Cli;
using LogAnaliz.Parsing;
using LogAnaliz.Reporting;

namespace LogAnaliz;

public static class Program
{
    public static int Main(string[] args)
    {
        Options options;
        try
        {
            options = Options.Parse(args);
        }
        catch (ArgumentException ex)
        {
            Console.Error.WriteLine($"Hata: {ex.Message}");
            Console.Error.WriteLine(Options.Usage);
            return 2;
        }

        if (options.ShowHelp)
        {
            Console.WriteLine(Options.Usage);
            return 0;
        }

        if (options.GenerateSamplePath is { } samplePath)
        {
            SampleGenerator.WriteTo(samplePath);
            Console.WriteLine($"Ornek log yazildi: {samplePath}");
            return 0;
        }

        if (options.Files.Count == 0)
        {
            Console.Error.WriteLine(Options.Usage);
            return 2;
        }

        var missing = options.Files.FirstOrDefault(f => !File.Exists(f));
        if (missing is not null)
        {
            Console.Error.WriteLine($"Hata: dosya bulunamadi: {missing}");
            return 1;
        }

        var analyzer = new LogAnalyzer(
            new AnalysisFilter(options.From, options.To, options.Status),
            options.NotFoundThreshold);

        try
        {
            foreach (var file in options.Files)
            {
                foreach (var line in LogReader.ReadLines(file))
                {
                    analyzer.AddLine(line);
                }
            }
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"Hata: dosya okunamadi: {ex.Message}");
            return 1;
        }

        var report = analyzer.BuildReport(string.Join(", ", options.Files), options.Top);

        Console.WriteLine(options.Json ? JsonReporter.Render(report) : TextReporter.Render(report));

        if (options.HtmlPath is { } htmlPath)
        {
            File.WriteAllText(htmlPath, HtmlReporter.Render(report));
            Console.Error.WriteLine($"HTML rapor yazildi: {htmlPath}");
        }

        return 0;
    }
}
