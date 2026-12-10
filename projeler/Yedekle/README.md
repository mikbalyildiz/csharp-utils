# Yedekle

[Türkçe](#türkçe) | [English](#english)

## Türkçe

### Nedir?

Yedekle, .NET 8 ile yazılmış, harici paket kullanmayan artımlı bir yedekleme aracıdır.
Her çalıştırmada hedef klasörde zaman damgalı bir yedek (`hedef/2026-12-10_2105/`) oluşturur
ve yalnızca değişen dosyaları kopyalar.

- Değişiklik tespiti: boyut + değiştirilme zamanı; `--hash` ile SHA-256.
- Değişmeyen dosyalar, işletim sistemi destekliyorsa önceki yedeğe **sabit bağlantı** (hard link) ile bağlanır;
  desteklemiyorsa `manifest.json` içinde önceki yedeğe referans olarak kaydedilir.
- `--zip` ile her yedek tek bir `yedek.zip` dosyasına yazılır.
- Hariç tutma: `--haric "*.tmp;node_modules;bin;obj"` ve kaynak kökündeki `.yedekignore` dosyası.
- `liste`, `geri-yukle`, `temizle --sakla N` komutları ve her komutta `--kuru` (kuru çalışma).
- İlerleme çıktısı ve özet (dosya sayısı, bayt, süre).

### Gereksinimler

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- Windows, Linux veya macOS

### Tek komutla çalıştırma

```bash
dotnet run --project src/Yedekle -- ~/Belgeler /mnt/yedek
```

Bağımsız bir çalıştırılabilir dosya üretmek için:

```bash
dotnet publish src/Yedekle -c Release -o yayin
./yayin/yedekle yardim
```

### Örnekler

İlk yedek:

```text
$ yedekle ~/proje /mnt/yedek --haric "*.tmp;node_modules;bin;obj"
Yedek: /home/ikbal/proje -> /mnt/yedek/2026-12-10_2105
  3 dosya bulundu, önceki yedek yok (tam yedek).
  [1/3] + .yedekignore (11 B)
  [2/3] + a.txt (6 B)
  [3/3] + docs/r.md (4 B)

Özet: 2026-12-10_2105
  Dosya       : 3 (21 B)
  Değişen     : 3 (21 B kopyalandı)
  Değişmeyen  : 0 (0 sabit bağlantı)
  Hariç       : 2
  Süre        : 0.09 sn
```

Bir dosya değiştikten sonra:

```text
$ yedekle ~/proje /mnt/yedek --haric "*.tmp;node_modules;bin;obj"
Yedek: /home/ikbal/proje -> /mnt/yedek/2026-12-10_2130
  3 dosya bulundu, karşılaştırılan yedek: 2026-12-10_2105
  [2/3] ~ a.txt (14 B)

Özet: 2026-12-10_2130
  Dosya       : 3 (29 B)
  Değişen     : 1 (14 B kopyalandı)
  Değişmeyen  : 2 (2 sabit bağlantı)
  Hariç       : 2
  Süre        : 0.08 sn
```

Yedekleri listeleme, geri yükleme ve temizleme:

```text
$ yedekle liste /mnt/yedek
Yedek                Tür      Dosya     Toplam       Yeni
2026-12-10_2105      klasör       3       21 B       21 B
2026-12-10_2130      klasör       3       29 B       14 B
2 yedek.

$ yedekle geri-yukle /mnt/yedek 2026-12-10_2130 ~/geri
Geri yükleme: 2026-12-10_2130 -> /home/ikbal/geri
  [1/3] .yedekignore (11 B)
  [2/3] a.txt (14 B)
  [3/3] docs/r.md (4 B)

3 dosya, 29 B geri yüklendi.

$ yedekle temizle /mnt/yedek --sakla 7 --kuru
Silinecek yedek yok (2 yedek, sınır 7).
```

`.yedekignore` örneği (satır başına bir desen, `#` ile yorum):

```text
# Derleme çıktıları
bin
obj
*.log
docs/taslak/**
```

Eğik çizgi içermeyen desenler her klasör/dosya adına uyar; eğik çizgi içerenler kaynak köküne göre yola uyar.
`*` tek bir yol parçası içinde, `**` klasörler boyunca eşleşir.

### Zamanlama

**Windows Görev Zamanlayıcı** (her gün 21:00):

```powershell
schtasks /Create /SC DAILY /ST 21:00 /TN "Yedekle" /TR "C:\Araclar\yedekle.exe C:\Users\ikbal\Belgeler D:\Yedek"
```

Eski yedekleri haftalık temizlemek için:

```powershell
schtasks /Create /SC WEEKLY /D SUN /ST 22:00 /TN "Yedekle Temizle" /TR "C:\Araclar\yedekle.exe temizle D:\Yedek --sakla 14"
```

**cron** (Linux/macOS, `crontab -e`):

```cron
# Her gün 21:05'te yedekle, her pazar en yeni 14 yedeği tut
5 21 * * * /usr/local/bin/yedekle /home/ikbal/Belgeler /mnt/yedek --haric "*.tmp;node_modules" >> /var/log/yedekle.log 2>&1
0 22 * * 0 /usr/local/bin/yedekle temizle /mnt/yedek --sakla 14 >> /var/log/yedekle.log 2>&1
```

### Komutlar

| Komut | Açıklama |
|---|---|
| `yedekle <kaynak> <hedef>` | Yeni artımlı yedek oluşturur |
| `yedekle liste <hedef>` | Yedekleri tarih, tür, dosya sayısı ve boyutla listeler |
| `yedekle geri-yukle <hedef> <yedek> <klasor>` | Bir yedeği klasöre geri yükler |
| `yedekle temizle <hedef> --sakla N` | En yeni N yedeği tutar, gerisini siler |
| `yedekle yardim` | Kullanım bilgisini gösterir |

| Seçenek | Açıklama |
|---|---|
| `--hash` | Değişiklikleri SHA-256 ile tespit eder |
| `--zip` | Yedeği tek bir `yedek.zip` dosyasına yazar |
| `--haric "d1;d2"` | Hariç tutulacak desenler |
| `--sakla N` | `temizle` için tutulacak yedek sayısı |
| `--kuru` | Kuru çalışma: hiçbir şey yazmaz veya silmez |

Çıkış kodları: `0` başarılı, `1` komut verilmedi, `2` hata.

### Nasıl çalışır?

Her yedek klasöründe bir `manifest.json` bulunur. Her dosya için yol, boyut, değiştirilme zamanı,
isteğe bağlı SHA-256 ve verinin hangi yedekte tutulduğu (`Snapshot`) ile saklama biçimi
(`copied`, `linked`, `reference`) kaydedilir. `temizle`, silinecek bir yedeğe referans veren dosyaları
önce saklanan en eski yedeğe taşır; böylece kalan her yedek geri yüklenebilir olmaya devam eder.

### Testler

```bash
dotnet test
```

xUnit testleri geçici klasörlerde değişiklik tespitini, hariç tutmayı, geri yükleme turunu (klasör ve zip)
ve saklama politikasını doğrular.

### Lisans

MIT, ayrıntılar için [LICENSE](LICENSE) dosyasına bakın.

---

## English

### What is it?

Yedekle is a dependency-free incremental backup tool for .NET 8. Each run creates a timestamped snapshot
(`target/2026-12-10_2105/`) and copies only the files that changed.

- Change detection by size + modification time, or SHA-256 with `--hash`.
- Unchanged files are **hard-linked** to the previous snapshot when the OS supports it; otherwise
  they are recorded in `manifest.json` as a reference to the snapshot holding the data.
- `--zip` writes one `yedek.zip` per snapshot.
- Excludes via `--haric "*.tmp;node_modules;bin;obj"` and a `.yedekignore` file in the source root.
- `liste` (list), `geri-yukle` (restore), `temizle --sakla N` (keep last N) and `--kuru` (dry run) everywhere.
- Progress output and a summary (files, bytes, duration).

### Requirements

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- Windows, Linux or macOS

### One-command run

```bash
dotnet run --project src/Yedekle -- ~/Documents /mnt/backup
```

### Examples

```text
$ yedekle ~/project /mnt/backup --hash
$ yedekle ~/project /mnt/backup --zip --haric "*.tmp;bin;obj"
$ yedekle liste /mnt/backup
$ yedekle geri-yukle /mnt/backup 2026-12-10_2130 ~/restored
$ yedekle temizle /mnt/backup --sakla 7 --kuru
```

The output is the same as in the Turkish section above; the tool's messages are in Turkish.

### Scheduling

Windows Task Scheduler:

```powershell
schtasks /Create /SC DAILY /ST 21:00 /TN "Yedekle" /TR "C:\Tools\yedekle.exe C:\Users\me\Documents D:\Backup"
```

cron:

```cron
5 21 * * * /usr/local/bin/yedekle /home/me/Documents /mnt/backup >> /var/log/yedekle.log 2>&1
0 22 * * 0 /usr/local/bin/yedekle temizle /mnt/backup --sakla 14 >> /var/log/yedekle.log 2>&1
```

### Commands

| Command | Description |
|---|---|
| `yedekle <source> <target>` | Create a new incremental snapshot |
| `yedekle liste <target>` | List snapshots |
| `yedekle geri-yukle <target> <snapshot> <folder>` | Restore a snapshot into a folder |
| `yedekle temizle <target> --sakla N` | Keep the newest N snapshots, delete the rest |
| `yedekle yardim` | Show usage |

Options: `--hash` (SHA-256 detection), `--zip` (one ZIP per snapshot), `--haric "p1;p2"` (exclude patterns),
`--sakla N` (snapshots to keep), `--kuru` (dry run).

### Tests

```bash
dotnet test
```

### License

MIT, see [LICENSE](LICENSE).
