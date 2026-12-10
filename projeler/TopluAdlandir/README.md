# TopluAdlandir

[Türkçe](#türkçe) | [English](#english)

## Türkçe

### Nedir?

TopluAdlandir, bir dizindeki dosyaları kurallara göre toplu olarak yeniden adlandıran bir komut satırı aracıdır. Varsayılan olarak yalnızca önizleme tablosu gösterir; dosyalar `--uygula` verilmedikçe değişmez. Aynı hedefe giden dosyaları ve var olan dosyaların üzerine yazmayı engeller, `a→b, b→a` gibi döngüleri geçici adlar üzerinden güvenle çözer ve her uygulamadan sonra `geri-al` ile tersine çevrilebilen bir kayıt dosyası (`.topluadlandir-geri-al.json`) bırakır.

### Gereksinimler

- .NET 8 SDK
- Çalışma zamanında ek paket gerekmez.

### Çalıştırma

```bash
dotnet run --project src/TopluAdlandir -- yardim
dotnet run --project src/TopluAdlandir -- <dizin> [kurallar] [--filtre *.jpg] [--uygula]
dotnet run --project src/TopluAdlandir -- geri-al <dizin>
```

Kurallar şu sırayla uygulanır: bul/değiştir, şablon, büyük/küçük harf, Türkçe temizleme.

### Örnekler

Tatil fotoğraflarını numaralandırma:

```text
$ TopluAdlandir ~/Resimler --filtre "*.JPG" --sablon "tatil_{n:000}{ext}" --kucuk
ESKİ AD       YENİ AD        DURUM
------------  -------------  -----
IMG_0412.JPG  tatil_001.jpg  değişecek
IMG_0413.JPG  tatil_002.jpg  değişecek
Toplam: 2 dosya, 2 değişecek, 0 çakışma.
Önizleme. Uygulamak için --uygula ekleyin.
```

Türkçe karakterleri temizleme:

```text
$ TopluAdlandir ~/Resimler --filtre "*.png" --turkce-temizle --kucuk
ESKİ AD          YENİ AD          DURUM
---------------  ---------------  -----
Gül Bahçesi.png  gul-bahcesi.png  değişecek
Toplam: 1 dosya, 1 değişecek, 0 çakışma.
Önizleme. Uygulamak için --uygula ekleyin.
```

Düzenli ifade grupları ve dosya tarihi:

```text
$ TopluAdlandir ~/Resimler --filtre "*.JPG" --regex --bul '^IMG_(\d+)' --degistir 'foto-$1' --sablon '{tarih}_{ad}{ext}'
ESKİ AD       YENİ AD                   DURUM
------------  ------------------------  -----
IMG_0412.JPG  2026-07-14_foto-0412.JPG  değişecek
IMG_0413.JPG  2026-07-14_foto-0413.JPG  değişecek
Toplam: 2 dosya, 2 değişecek, 0 çakışma.
Önizleme. Uygulamak için --uygula ekleyin.
```

Çakışma (hiçbir dosya değiştirilmez, çıkış kodu 1):

```text
$ TopluAdlandir ~/Resimler --filtre "*.JPG" --sablon "notlar.txt"
ESKİ AD       YENİ AD     DURUM
------------  ----------  -----
IMG_0412.JPG  notlar.txt  ÇAKIŞMA: aynı hedef
IMG_0413.JPG  notlar.txt  ÇAKIŞMA: aynı hedef
Toplam: 2 dosya, 0 değişecek, 2 çakışma.
Çakışmalar var; hiçbir dosya değiştirilmedi.
```

### Seçenekler

| Seçenek | Açıklama |
|---|---|
| `--bul <metin>` | Aranacak metin (dosya adının tamamında) |
| `--degistir <metin>` | Yerine konacak metin (varsayılan boş) |
| `--regex` | `--bul` değerini düzenli ifade olarak kullan; `$1`, `${ad}` grupları desteklenir |
| `--sablon <şablon>` | Yeni ad şablonu. Jetonlar: `{ad}` (uzantısız ad), `{ext}` (noktalı uzantı), `{n}` / `{n:000}` (sıra no), `{tarih}` / `{tarih:yyyyMMdd}` (dosya değiştirme tarihi) |
| `--kucuk` | Türkçe kurallarla küçük harf (`I→ı`, `İ→i`) |
| `--buyuk` | Türkçe kurallarla büyük harf (`i→İ`, `ı→I`) |
| `--turkce-temizle` | `ç→c ğ→g ı→i ö→o ş→s ü→u` (büyük harfler dahil), boşluk → `-` |
| `--filtre <desen>` | Yalnızca desene uyan dosyalar (varsayılan `*`) |
| `--uygula` | Önizleme yerine dosyaları gerçekten yeniden adlandır |
| `geri-al [dizin]` | Son uygulanan işlemi geri al |
| `yardim` | Yardım metnini göster |

Çıkış kodları: `0` başarılı, `1` çakışma veya hata, `2` hatalı kullanım. Sıra numarası, dosya adlarının sıralı (ordinal) dizilişine göre verilir.

### Testler

```bash
dotnet test
```

Testler her senaryo için geçici bir dizin oluşturur ve sonunda siler.

## English

### What is it?

TopluAdlandir is a command-line tool that renames the files in a directory in bulk according to rules. By default it only prints a preview table; nothing changes unless `--uygula` is given. It refuses duplicate targets and overwriting existing files, resolves cycles such as `a→b, b→a` safely through temporary names, and after each applied batch leaves a log (`.topluadlandir-geri-al.json`) that `geri-al` can reverse.

### Requirements

- .NET 8 SDK
- No runtime packages.

### Running

```bash
dotnet run --project src/TopluAdlandir -- yardim
dotnet run --project src/TopluAdlandir -- <directory> [rules] [--filtre *.jpg] [--uygula]
dotnet run --project src/TopluAdlandir -- geri-al <directory>
```

Rules are applied in this order: find/replace, template, case, Turkish cleanup.

### Examples

See the Turkish section above for the preview output; the commands are the same:

```bash
# Number holiday photos: IMG_0412.JPG -> tatil_001.jpg
TopluAdlandir ~/Pictures --filtre "*.JPG" --sablon "tatil_{n:000}{ext}" --kucuk

# Strip Turkish letters: "Gül Bahçesi.png" -> gul-bahcesi.png
TopluAdlandir ~/Pictures --filtre "*.png" --turkce-temizle --kucuk

# Regex groups plus file date: IMG_0412.JPG -> 2026-07-14_foto-0412.JPG
TopluAdlandir ~/Pictures --filtre "*.JPG" --regex --bul '^IMG_(\d+)' --degistir 'foto-$1' --sablon '{tarih}_{ad}{ext}'

# Apply, then undo
TopluAdlandir ~/Pictures --sablon "tatil_{n:000}{ext}" --uygula
TopluAdlandir geri-al ~/Pictures
```

### Options

| Option | Description |
|---|---|
| `--bul <text>` | Text to find (anywhere in the file name) |
| `--degistir <text>` | Replacement text (empty by default) |
| `--regex` | Treat `--bul` as a regular expression; `$1` and `${name}` groups work |
| `--sablon <template>` | Name template. Tokens: `{ad}` (name without extension), `{ext}` (extension with dot), `{n}` / `{n:000}` (counter), `{tarih}` / `{tarih:yyyyMMdd}` (file modification date) |
| `--kucuk` | Lower-case with Turkish rules (`I→ı`, `İ→i`) |
| `--buyuk` | Upper-case with Turkish rules (`i→İ`, `ı→I`) |
| `--turkce-temizle` | `ç→c ğ→g ı→i ö→o ş→s ü→u` (upper case too), whitespace → `-` |
| `--filtre <pattern>` | Only files matching the pattern (default `*`) |
| `--uygula` | Actually rename instead of previewing |
| `geri-al [directory]` | Undo the last applied batch |
| `yardim` | Show help |

Exit codes: `0` success, `1` conflict or error, `2` usage error. The counter follows the ordinal order of file names.

### Tests

```bash
dotnet test
```

Each test works in its own temporary directory, which is removed afterwards.

## License

MIT, see [LICENSE](LICENSE).
