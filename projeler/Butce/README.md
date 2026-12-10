# Butce

Komut satırından kişisel bütçe takibi için küçük bir .NET 8 uygulaması. Gelir ve giderlerinizi kaydeder, aylık rapor çıkarır, kategori bütçelerini izler ve CSV ile veri alışverişi yapar. Üçüncü parti çalışma zamanı paketi kullanmaz.

## Özellikler

- Gelir/gider kaydı; tutarlar `decimal` olarak saklanır
- Türkçe para biçimi: `₺1.234,50`
- Aylık rapor: gelir, gider, bakiye, kategori payları ve metin tabanlı çubuk grafik, önceki ayla karşılaştırma
- Kategori başına aylık bütçe limiti ve aşımda uyarı
- CSV dışa/içe aktarma
- Veriler JSON dosyasında (`~/.butce/veri.json`, `--veri` ile değiştirilebilir)
- Renkli konsol çıktısı (`NO_COLOR` ortam değişkeni ile kapatılabilir)

## Gereksinimler

- .NET 8 SDK

## Çalıştırma

```bash
dotnet run --project src/Butce -- yardim
```

## Örnek oturum

```text
$ butce ekle gelir 30000 maas --tarih 2026-11-01
$ butce ekle gider 3200 market --tarih 2026-11-10
$ butce ekle gelir 30000 maas --tarih 2026-12-01
$ butce butce koy market 4000
Bütçe ayarlandı: market için aylık ₺4.000,00
$ butce ekle gider 2500 market "haftalık alışveriş" --tarih 2026-12-05
$ butce ekle gider 1750,50 market --tarih 2026-12-08
Gider eklendi (#5): ₺1.750,50 · market · 2026-12-08
Uyarı: 'market' bütçesi aşıldı — ₺4.250,50 / ₺4.000,00 (fazla: ₺250,50)
$ butce ekle gider 1.234,50 ulasim "akbil, otobüs" --tarih 2026-12-03
$ butce ekle gider 8500 kira --tarih 2026-12-01
$ butce rapor --ay 2026-12
Aylık Rapor — Aralık 2026
────────────────────────────────────────────────────
Gelir  : ₺30.000,00
Gider  : ₺13.985,00
Bakiye : ₺16.015,00

Kategorilere göre giderler
kira         ₺8.500,00   %60,8  ████████████░░░░░░░░
market       ₺4.250,50   %30,4  ██████░░░░░░░░░░░░░░
ulasim       ₺1.234,50    %8,8  ██░░░░░░░░░░░░░░░░░░

Önceki ay (Kasım 2026) ile karşılaştırma
Gelir  :   ₺30.000,00 →   ₺30.000,00  ▲ +%0,0
Gider  :    ₺3.200,00 →   ₺13.985,00  ▲ +%337,0

Uyarı: 'market' bütçesi aşıldı — ₺4.250,50 / ₺4.000,00 (fazla: ₺250,50)
```

(`butce` yerine `dotnet run --project src/Butce --` yazabilirsiniz.)

## Komutlar

| Komut | Açıklama |
|---|---|
| `ekle gider <tutar> <kategori> [açıklama] [--tarih yyyy-aa-gg]` | Gider ekler (tarih verilmezse bugün) |
| `ekle gelir <tutar> <kategori> [açıklama] [--tarih yyyy-aa-gg]` | Gelir ekler |
| `liste [--ay yyyy-aa]` | Ayın işlemlerini listeler |
| `rapor [--ay yyyy-aa]` | Aylık özet, kategori dağılımı, önceki ay karşılaştırması |
| `butce koy <kategori> <limit>` | Kategori için aylık limit belirler |
| `butce liste [--ay yyyy-aa]` | Bütçe kullanımını gösterir |
| `sil <id>` | Kaydı siler |
| `disa-aktar --csv <dosya.csv>` | Tüm kayıtları CSV'ye yazar |
| `ice-aktar <dosya.csv>` | CSV'den kayıt ekler (yeni kimlik numaraları atanır) |
| `yardim` | Yardım metnini gösterir |

Tüm komutlar `--veri <dosya.json>` seçeneğini kabul eder. Tutarlar `250`, `250.75`, `250,75` veya `1.234,50` biçiminde yazılabilir.

## Testler

```bash
dotnet test
```

Testler (xUnit) komut ayrıştırmayı, rapor hesaplarını, bütçe uyarılarını ve CSV/JSON gidiş-dönüşünü kapsar.

## Lisans

MIT — ayrıntılar için `LICENSE` dosyasına bakın.

---

## English

**Butce** ("budget" in Turkish) is a small .NET 8 command-line personal budget tracker. It records income and expenses, produces monthly reports, tracks per-category budgets and exchanges data via CSV. It has no third-party runtime dependencies. The command names and output are in Turkish.

### Features

- Income/expense entries stored as `decimal`
- Turkish currency formatting: `₺1.234,50`
- Monthly report: income, expense, balance, per-category totals with percentage and a text bar chart, comparison with the previous month
- Monthly spending limits per category with warnings when exceeded
- CSV export/import
- Data kept in a JSON file (`~/.butce/veri.json` by default, override with `--veri`)
- Colored console output (disable with the `NO_COLOR` environment variable)

### Requirements

- .NET 8 SDK

### Run

```bash
dotnet run --project src/Butce -- yardim
```

### Example session

See the Turkish example above; the same commands produce the report shown there:

```text
$ butce rapor --ay 2026-12
Aylık Rapor — Aralık 2026
Gelir  : ₺30.000,00        (income)
Gider  : ₺13.985,00        (expense)
Bakiye : ₺16.015,00        (balance)
kira         ₺8.500,00   %60,8  ████████████░░░░░░░░
market       ₺4.250,50   %30,4  ██████░░░░░░░░░░░░░░
ulasim       ₺1.234,50    %8,8  ██░░░░░░░░░░░░░░░░░░
...
Uyarı: 'market' bütçesi aşıldı — ₺4.250,50 / ₺4.000,00 (fazla: ₺250,50)
```

### Commands

| Command | Description |
|---|---|
| `ekle gider <amount> <category> [description] [--tarih yyyy-mm-dd]` | Add an expense (defaults to today) |
| `ekle gelir <amount> <category> [description] [--tarih yyyy-mm-dd]` | Add income |
| `liste [--ay yyyy-mm]` | List entries of a month |
| `rapor [--ay yyyy-mm]` | Monthly summary, category breakdown, previous-month comparison |
| `butce koy <category> <limit>` | Set a monthly limit for a category |
| `butce liste [--ay yyyy-mm]` | Show budget usage |
| `sil <id>` | Delete an entry |
| `disa-aktar --csv <file.csv>` | Export all entries to CSV |
| `ice-aktar <file.csv>` | Import entries from CSV (fresh ids are assigned) |
| `yardim` | Show help |

Every command accepts `--veri <file.json>`. Amounts may be written as `250`, `250.75`, `250,75` or `1.234,50`.

### Tests

```bash
dotnet test
```

The xUnit suite covers command parsing, report math, budget warnings and CSV/JSON round trips.

### License

MIT — see `LICENSE`.
