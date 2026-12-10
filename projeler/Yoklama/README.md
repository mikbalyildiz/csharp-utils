# Yoklama

Öğretmenler için komut satırından çalışan, sade bir yoklama takip aracı.
Sınıf listesini CSV'den alır, her ders için yoklamayı birkaç tuşla kaydeder,
öğrenci bazında devamsızlık raporu çıkarır ve sınırı aşanları uyarır.

## Gereksinimler

- [.NET 8 SDK](https://dotnet.microsoft.com/download)
- Başka paket gerekmez; veriler `~/.yoklama/veri.json` dosyasında tutulur.

## Hızlı başlangıç

```bash
dotnet run --project src/Yoklama -- yardim
```

## Örnek oturum

```text
$ dotnet run --project src/Yoklama -- sinif ekle 12A ornek/ogrenciler.csv
12A sınıfına 20 öğrenci eklendi.

$ dotnet run --project src/Yoklama -- al 12A --tarih 2026-12-10 --ders 2
12A · 10.12.2026 · 2. ders
Enter = var, y = yok, g = geç, i = izinli
   1  Ahmet Yılmaz                 >
   2  Ayşe Kaya                    > y
   3  Mehmet Demir                 > g
   ...
Yoklama kaydedildi: 12A 2026-12-10 2. ders — var 15, yok 3, geç 1, izinli 1

$ dotnet run --project src/Yoklama -- al 12A --tarih 2026-12-11 --ders 1 --yok 5,12,17

$ dotnet run --project src/Yoklama -- rapor 12A
12A devamsızlık raporu · 12 ders, 11 gün · sınır 10 gün
  No  Ad Soyad                    Yok  Geç İzin    Gün      %
--------------------------------------------------------------
   3  Mehmet Demir                  0    1    0      0    0.0
   5  Mustafa Şahin                12    0    0     11  100.0  ! sınır aşıldı
   8  Elif Aydın                    0    0    1      0    0.0
  12  Merve Aslan                  12    0    0     11  100.0  ! sınır aşıldı
  17  Furkan Polat                  1    0    0    0.5    8.3
  ...
2 öğrenci devamsızlık sınırını aştı.
```

**Hesaplama:** Devamsız gün tarih bazında sayılır. O gün kaydı alınan derslerin
hepsinde yok olan öğrenci 1 gün, dört dersin ikisinde yok olan 0,5 gün devamsız
sayılır. İzinli dersler ayrı gösterilir ve sınıra eklenmez. `%` sütunu, kaydı
alınan derslerin yüzde kaçında öğrencinin yok olduğunu gösterir. Varsayılan
sınır MEB'deki özürsüz devamsızlık sınırı gibi 10 gündür; `--sinir` ile
değiştirilebilir. Sınırın %80'ini geçenler sarı, aşanlar kırmızı gösterilir.

## Komutlar

| Komut | Açıklama |
|---|---|
| `sinif ekle 12A ogrenciler.csv` | Öğrenci listesini içe aktarır (`no,ad,soyad` veya `no;ad soyad`) |
| `sinif liste` | Kayıtlı sınıfları listeler |
| `al 12A [--tarih 2026-12-10] [--ders 2]` | Etkileşimli yoklama: Enter=var, y=yok, g=geç, i=izinli |
| `al 12A --yok 5,12,17 [--gec 3] [--izinli 8]` | Etkileşimsiz yoklama; diğerleri var sayılır |
| `al 12A --hepsi-var` | Herkesi var olarak işaretler |
| `rapor 12A [--sinir 10]` | Öğrenci bazında devamsızlık özeti |
| `rapor 12A --html rapor.html` | Yazdırılabilir HTML rapor |
| `disa-aktar --csv [dosya.csv] [--sinif 12A]` | Tüm kayıtları CSV olarak verir |
| `yardim` | Yardım metni |

Her komut `--veri baska.json` ile farklı bir veri dosyası kullanabilir.
Aynı tarih ve ders için yoklama tekrar alınırsa eski kaydın yerine geçer.
Renkleri kapatmak için `NO_COLOR` ortam değişkenini tanımlayın.

## Testler

```bash
dotnet test
```

## Lisans

MIT — ayrıntılar için [LICENSE](LICENSE).

---

# English

## What

Yoklama ("roll call") is a small command-line attendance tracker for teachers.
It imports a class list from CSV, records attendance per lesson with single
key presses, produces per-student absence reports and warns when a student
goes over the absence limit.

## Requirements

- [.NET 8 SDK](https://dotnet.microsoft.com/download)
- No other packages; data lives in `~/.yoklama/veri.json`.

## Run

```bash
dotnet run --project src/Yoklama -- yardim
```

## Example session

```text
$ dotnet run --project src/Yoklama -- sinif ekle 12A ornek/ogrenciler.csv
12A sınıfına 20 öğrenci eklendi.

$ dotnet run --project src/Yoklama -- al 12A --tarih 2026-12-10 --ders 2 --yok 5,12,17

$ dotnet run --project src/Yoklama -- rapor 12A --sinir 10
12A devamsızlık raporu · 12 ders, 11 gün · sınır 10 gün
  No  Ad Soyad                    Yok  Geç İzin    Gün      %
--------------------------------------------------------------
   5  Mustafa Şahin                12    0    0     11  100.0  ! sınır aşıldı
  17  Furkan Polat                  1    0    0    0.5    8.3
2 öğrenci devamsızlık sınırını aştı.
```

Absence days are counted per date: missing every recorded lesson of a day is
one day, missing two of four lessons is half a day. Excused (`izinli`) lessons
are listed separately and do not count towards the limit (default 10 days,
change it with `--sinir`). `%` is the share of recorded lessons missed.

## Commands

| Command | Description |
|---|---|
| `sinif ekle 12A students.csv` | Import a class list (`no,ad,soyad` or `no;full name`) |
| `sinif liste` | List classes |
| `al 12A [--tarih YYYY-MM-DD] [--ders N]` | Interactive roll call: Enter=present, y=absent, g=late, i=excused |
| `al 12A --yok 5,12,17 [--gec 3] [--izinli 8]` | Non-interactive; everyone else is present |
| `al 12A --hepsi-var` | Mark everyone present |
| `rapor 12A [--sinir 10]` | Per-student absence report |
| `rapor 12A --html report.html` | Printable HTML report |
| `disa-aktar --csv [file.csv] [--sinif 12A]` | Export all records as CSV |
| `yardim` | Help |

Every command accepts `--veri other.json` to use a different data file.

## Tests

```bash
dotnet test
```

## License

MIT — see [LICENSE](LICENSE).
