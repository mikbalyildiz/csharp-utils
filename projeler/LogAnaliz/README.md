# LogAnaliz

Nginx/Apache erisim loglari (combined log format) icin hizli, bagimliliksiz bir komut satiri analiz araci.

## Turkce

### Ne yapar?

LogAnaliz, `access.log` dosyalarini (duz metin veya `.gz`) satir satir akis halinde okur; bu sayede cok buyuk dosyalar bellege yuklenmeden islenir. Rapor su bilgileri icerir:

- Toplam istek, benzersiz IP sayisi, aktarilan toplam veri
- En cok istek yapan IP'ler, en cok istenen yollar, en yaygin user agent'lar
- Durum kodu dagilimi (2xx/3xx/4xx/5xx ve kod bazinda)
- Saatlik istek histogrami (metin tabanli)
- Supheli aktivite: tek IP'den cok sayida 404, `/wp-login.php`, `/.env`, `/.git` gibi yollarin taranmasi, SQL enjeksiyonu kaliplari
- Ciktilar: konsol, JSON (`--json`) ve tek dosyalik HTML rapor (`--html`)

### Gereksinimler

- .NET 8 SDK
- Calisma zamaninda ucuncu parti paket kullanilmaz.

### Tek komutla calistirma

```bash
dotnet run --project src/LogAnaliz -- ornek/access.log
```

Birden fazla dosya verilebilir: `dotnet run --project src/LogAnaliz -- /var/log/nginx/access.log /var/log/nginx/access.log.1.gz`

### Ornek cikti

```text
== LogAnaliz raporu: ornek/access.log ==
Toplam istek      : 297
Benzersiz IP      : 12
Aktarilan veri    : 5.18 MB
Hatali satir      : 3 / 300
Zaman araligi     : 2024-05-14 00:15:01 +03:00 - 2024-05-15 22:52:37 +03:00

-- Durum kodu siniflari --
  2xx         215   72.4%
  3xx          29    9.8%
  4xx          37   12.5%
  5xx          16    5.4%
  Kodlar: 200=215, 301=13, 304=16, 404=37, 500=8, 502=8

-- En cok istek yapan IP'ler --
        35  192.0.2.88
        33  198.51.100.7
        30  203.0.113.24

-- En cok istenen yollar --
        46  /
        32  /api/v1/products
        30  /static/js/app.js

-- En yaygin user agent'lar --
        54  Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML...
        51  Mozilla/5.0 (compatible; Googlebot/2.1; +http://www.google.com/bot....
        42  curl/8.5.0

-- Saatlik istek dagilimi --
...
-- Supheli aktivite --
  45.95.147.236    Excessive 404 responses    x27    -
  45.95.147.236    Sensitive path probe       x19    /.aws/credentials
  185.220.101.33   SQL injection pattern      x8     /urunler?id=1%27%20UNION%20SELECT%20username,password%20F...
```

### Secenekler

| Secenek | Aciklama | Ornek |
|---|---|---|
| `--ilk <N>` | Listelerde gosterilecek kayit sayisi (varsayilan 10) | `--ilk 20` |
| `--tarih-aralik <A>..<B>` | Tarih araligi; uclardan biri bos birakilabilir. Saat dilimi verilmezse UTC kabul edilir, yalnizca tarih verilen bitis gunun sonunu kapsar | `--tarih-aralik 2024-05-14..2024-05-15T12:00` |
| `--durum <kod>` | Yalnizca belirtilen HTTP durum kodunu analiz eder | `--durum 404` |
| `--json` | Raporu JSON olarak yazdirir | `--json > rapor.json` |
| `--html <dosya>` | Bagimsiz (harici kaynak gerektirmeyen) HTML rapor uretir | `--html rapor.html` |
| `--404-esik <N>` | Bir IP'nin supheli sayilmasi icin gereken 404 sayisi (varsayilan 10) | `--404-esik 5` |
| `--ornek-uret <dosya>` | Deterministik ornek log dosyasi uretir | `--ornek-uret ornek/access.log` |
| `-h`, `--yardim` | Yardim metnini gosterir | |

`ornek/access.log` dosyasi `--ornek-uret` ile uretilmistir (300 satir, birkac hatali satir, tarayici ve SQL enjeksiyonu denemeleri icerir).

### Testler

```bash
dotnet test
```

xUnit testleri ayristirici (gecerli/hatali satirlar), toplamalar, filtreler, gzip okuma, komut satiri secenekleri ve supheli aktivite tespitini kapsar.

### Lisans

MIT lisansi ile dagitilir. Ayrinti icin `LICENSE` dosyasina bakin.

## English

### What it does

LogAnaliz is a dependency-free command line analyzer for Nginx/Apache access logs in combined log format. It streams plain text or `.gz` files line by line, so large files are processed with constant memory per distinct key. The report covers:

- Total requests, unique IPs, total bytes transferred
- Top IPs, top paths (query strings ignored), top user agents
- Status code distribution (2xx/3xx/4xx/5xx and per code)
- Requests per hour of day as a text histogram
- Suspicious activity: many 404s from one IP, probes for paths such as `/wp-login.php`, `/.env`, `/.git`, and SQL injection patterns
- Output as console text, JSON (`--json`) or a standalone HTML report (`--html`)

### Requirements

- .NET 8 SDK
- No third-party runtime packages.

### Run with one command

```bash
dotnet run --project src/LogAnaliz -- ornek/access.log
```

### Sample output

See the Turkish section above; the console labels are in Turkish.

### Options

| Option | Description | Example |
|---|---|---|
| `--ilk <N>` | Number of entries in top lists (default 10) | `--ilk 20` |
| `--tarih-aralik <A>..<B>` | Date range, either side may be empty. Dates without an offset are UTC; a date-only end bound covers the whole day | `--tarih-aralik 2024-05-14..2024-05-15T12:00` |
| `--durum <code>` | Analyze only the given HTTP status code | `--durum 404` |
| `--json` | Print the report as JSON | `--json > report.json` |
| `--html <file>` | Write a standalone HTML report | `--html rapor.html` |
| `--404-esik <N>` | 404 count at which an IP is flagged (default 10) | `--404-esik 5` |
| `--ornek-uret <file>` | Generate a deterministic sample log | `--ornek-uret ornek/access.log` |
| `-h`, `--yardim` | Show help | |

### Tests

```bash
dotnet test
```

The xUnit suite covers the parser (valid and malformed lines), aggregations, filters, gzip reading, option parsing and suspicious activity detection.

### License

Released under the MIT License. See `LICENSE`.
