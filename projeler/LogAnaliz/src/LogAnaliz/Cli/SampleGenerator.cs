using System.Globalization;
using System.Text;
using LogAnaliz.Parsing;

namespace LogAnaliz.Cli;

/// <summary>
/// Generates a deterministic, realistic-looking access log for demos and manual testing.
/// </summary>
public static class SampleGenerator
{
    private static readonly string[] Ips =
    {
        "203.0.113.10", "203.0.113.24", "198.51.100.7", "198.51.100.42", "192.0.2.15",
        "192.0.2.88", "88.247.12.31", "78.180.44.9", "85.105.201.77", "31.223.5.140",
    };

    private static readonly (string Path, int Weight)[] Paths =
    {
        ("/", 20), ("/index.html", 6), ("/urunler", 10), ("/urunler/42", 6), ("/sepet", 5),
        ("/api/v1/products?page=1", 8), ("/api/v1/products?page=2", 4), ("/iletisim", 4),
        ("/static/css/site.css", 12), ("/static/js/app.js", 12), ("/images/logo.png", 10),
        ("/favicon.ico", 6), ("/login", 4), ("/blog/nginx-ipuclari", 3),
    };

    private static readonly string[] Agents =
    {
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/124.0.0.0 Safari/537.36",
        "Mozilla/5.0 (Macintosh; Intel Mac OS X 14_4) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/17.4 Safari/605.1.15",
        "Mozilla/5.0 (X11; Linux x86_64; rv:125.0) Gecko/20100101 Firefox/125.0",
        "Mozilla/5.0 (iPhone; CPU iPhone OS 17_4 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Mobile/15E148",
        "Mozilla/5.0 (compatible; Googlebot/2.1; +http://www.google.com/bot.html)",
        "curl/8.5.0",
    };

    private static readonly string[] ScannerPaths =
    {
        "/wp-login.php", "/.env", "/wp-admin/setup-config.php", "/.git/config", "/phpmyadmin/index.php",
        "/xmlrpc.php", "/admin.php", "/config.php.bak", "/backup.zip", "/old/", "/test.php", "/.aws/credentials",
    };

    public static IEnumerable<string> Generate(int count = 300, int seed = 42)
    {
        var random = new Random(seed);
        var start = new DateTimeOffset(2024, 5, 14, 0, 0, 0, TimeSpan.FromHours(3));
        var totalWeight = Paths.Sum(p => p.Weight);

        for (var i = 0; i < count; i++)
        {
            // Spread requests over 48 hours with a daytime peak.
            var hourOfDay = random.NextDouble() < 0.75 ? random.Next(8, 23) : random.Next(0, 24);
            var time = start.AddDays(random.Next(0, 2)).AddHours(hourOfDay)
                .AddMinutes(random.Next(60)).AddSeconds(random.Next(60));

            if (i % 97 == 50)
            {
                yield return "this line is not a valid access log entry";
                continue;
            }

            if (i % 11 == 3)
            {
                // Vulnerability scanner probing well-known paths.
                var path = ScannerPaths[random.Next(ScannerPaths.Length)];
                yield return Line("45.95.147.236", time, "GET", path, 404, 162, "-",
                    "Mozilla/5.0 (compatible; zgrab/0.x)");
                continue;
            }

            if (i % 37 == 7)
            {
                yield return Line("185.220.101.33", time, "GET",
                    "/urunler?id=1%27%20UNION%20SELECT%20username,password%20FROM%20users--", 500, 512, "-",
                    "sqlmap/1.8#stable (https://sqlmap.org)");
                continue;
            }

            var pick = random.Next(totalWeight);
            var chosen = Paths[0].Path;
            foreach (var (candidate, weight) in Paths)
            {
                if (pick < weight) { chosen = candidate; break; }
                pick -= weight;
            }

            var roll = random.Next(100);
            var status = roll < 82 ? 200 : roll < 89 ? 304 : roll < 93 ? 301 : roll < 98 ? 404 : 502;
            var bytes = status switch
            {
                200 => chosen.StartsWith("/images", StringComparison.Ordinal) ? random.Next(8_000, 120_000) : random.Next(900, 45_000),
                304 => 0,
                301 => 178,
                404 => 153,
                _ => 157,
            };
            var method = chosen == "/sepet" && random.Next(3) == 0 ? "POST" : "GET";
            var referer = random.Next(3) == 0 ? "https://www.google.com/" : "https://ornek-magaza.com.tr/";
            yield return Line(Ips[random.Next(Ips.Length)], time, method, chosen, status, bytes, referer,
                Agents[random.Next(Agents.Length)]);
        }
    }

    public static void WriteTo(string path, int count = 300)
    {
        var directory = Path.GetDirectoryName(Path.GetFullPath(path));
        if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
        // Sort valid lines chronologically, as real logs are; malformed lines keep their position.
        var lines = Generate(count).ToList();
        var valid = lines
            .Select(l => LogParser.TryParse(l, out var e) ? (Line: l, Entry: e) : (Line: l, Entry: null))
            .Where(x => x.Entry is not null)
            .OrderBy(x => x.Entry!.Timestamp)
            .Select(x => x.Line)
            .GetEnumerator();
        for (var i = 0; i < lines.Count; i++)
        {
            if (LogParser.TryParse(lines[i], out _) && valid.MoveNext())
            {
                lines[i] = valid.Current;
            }
        }
        File.WriteAllLines(path, lines, new UTF8Encoding(false));
    }

    private static string Line(string ip, DateTimeOffset time, string method, string path, int status,
        long bytes, string referer, string agent)
    {
        var timestamp = time.ToString("dd/MMM/yyyy:HH:mm:ss ", CultureInfo.InvariantCulture)
            + time.ToString("zzz", CultureInfo.InvariantCulture).Replace(":", string.Empty);
        var size = bytes == 0 ? "-" : bytes.ToString(CultureInfo.InvariantCulture);
        return $"{ip} - - [{timestamp}] \"{method} {path} HTTP/1.1\" {status} {size} \"{referer}\" \"{agent}\"";
    }
}
