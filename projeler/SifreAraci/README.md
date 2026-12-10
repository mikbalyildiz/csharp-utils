# SifreAraci

Güvenli şifre üretme, şifre gücü analizi ve özetleme (hash) için küçük, bağımlılıksız bir .NET 8 komut satırı aracı.

## Türkçe

### Ne yapar?

- **`uret`** — `RandomNumberGenerator` ile kriptografik olarak güvenli şifre üretir. Uzunluk, adet, rakam/sembol kullanımı ve karışabilen karakterleri (`I l 1 O 0 o` ...) çıkarma seçenekleri vardır. `--kelime` ile ~300 yaygın Türkçe kelimeden oluşan gömülü listeden hatırlanması kolay parolalar üretir.
- **`kontrol <şifre>`** — Şifre gücünü analiz eder: entropi (bit), karakter sınıfları, tekrar eden ve ardışık karakterler, klavye dizilimleri (`qwerty`, `asdf`, `1qaz` ...), en yaygın ~200 şifrelik gömülü liste kontrolü, tahmini kırılma süresi ve Türkçe öneriler. Şifre verilmezse gizli olarak sorulur (kabuk geçmişine düşmez).
- **`hash <metin>`** — SHA-256 özetini ve rastgele tuzlu PBKDF2-HMAC-SHA256 çıktısını açıklamasıyla gösterir.
- **`yardim`** — Tüm komut ve seçenekleri listeler.

Çıktı renklidir; çıktı yönlendirildiğinde veya `NO_COLOR` ortam değişkeni tanımlıyken renkler kapanır. Çalışma zamanında üçüncü parti paket kullanılmaz.

### Gereksinimler

- [.NET 8 SDK](https://dotnet.microsoft.com/download)

### Çalıştırma

```bash
dotnet run --project src/SifreAraci -- uret
```

### Örnekler

**Rastgele şifre**

```text
$ dotnet run --project src/SifreAraci -- uret -u 20 -a 2 --benzer-yok
Rastgele şifre (20 karakter)
  _CBpCiBsg3exLyYLj*5]
  !h%+B/8yVgeX!#7PjZn5
  Karakter havuzu:      77
  Entropi:              125.3 bit
```

**Kelime tabanlı parola**

```text
$ dotnet run --project src/SifreAraci -- uret --kelime --buyuk --sayi
Kelime tabanlı parola (6 kelime, 296 kelimelik liste)
  Bina-Vadi-Tandır-Sofra-Öğretmen-Leylek-14
  Entropi:              55.7 bit
```

**Şifre analizi**

```text
$ dotnet run --project src/SifreAraci -- kontrol 'Qwerty2024!'
Şifre analizi
  Güç:                  [###--] Orta
  Uzunluk:              11
  Karakter sınıfları:   küçük harf, büyük harf, rakam, sembol
  Havuz büyüklüğü:      95
  Ham entropi:          72.3 bit
  Etkin entropi:        39.4 bit
  Tahmini kırılma:      36 saniye
  Yaygın şifre:         hayır

Bulunan zayıf desenler
  - Klavye dizilimi: "Qwerty" (konum 1)
  - Yaygın şifre: "Qwerty" (konum 1)

Öneriler
  * Şifreyi en az 12 karakter yapın; uzunluk, güvenliğe en çok katkı sağlayan etkendir.
  * Klavye dizilimlerinden kaçının (ör. "qwerty", "asdf", "1qaz").
  * Şifrenin içinde yaygın bir şifre geçiyor; sonuna rakam eklemek onu güvenli yapmaz.
  * Hatırlaması kolay ve güçlü bir şifre için 'uret --kelime' ile kelime tabanlı parola deneyin.
```

Şifreyi komut satırına yazmak istemiyorsanız argümansız çalıştırın (`kontrol`), şifre `*` ile gizlenerek sorulur. Standart girdiden de okunabilir: `echo "..." | SifreAraci kontrol`.

**Özetleme**

```text
$ dotnet run --project src/SifreAraci -- hash merhaba -i 1000 --tuz AAAAAAAAAAAAAAAAAAAAAA==
SHA-256
  4c6bcdd55f3153e1939669ab1ec039e4059174dc25abdfcb2f58868849b4d61b
  Hızlı, tek yönlü bir özet fonksiyonudur. ...

PBKDF2-HMAC-SHA256
  Tuz (Base64):         AAAAAAAAAAAAAAAAAAAAAA==
  İterasyon:            1.000
  Özet (hex):           c7a972eaa3f1755b3c3a340e50ef63e88e5364566d57ebffb908c131f1a30348
  Saklama biçimi:       pbkdf2-sha256$1000$AAAAAAAAAAAAAAAAAAAAAA==$x6ly6qPxdVs8OjQOUO9j6I5TZFZtV+v/uQjBMfGjA0g=
```

Varsayılan iterasyon sayısı 600.000'dir (OWASP önerisi) ve tuz her çalıştırmada rastgele üretilir.

### Güç nasıl hesaplanır?

1. **Karakter havuzu:** Kullanılan sınıfların toplamı — küçük harf 26, büyük harf 26, rakam 10, sembol 33, Türkçe harf (`çğıöşü`) 12, diğer Unicode 100.
2. **Ham entropi:** `uzunluk × log2(havuz)`.
3. **Desenler:** 3+ tekrar (`aaa`), 3+ ardışık (`abc`, `987`), 4+ klavye dizilimi (US-QWERTY ve Türkçe-Q satırları, `1qaz2wsx` gibi çaprazlar, ters yönler dahil) ve şifre içinde geçen yaygın şifreler bulunur. Her desenin yalnızca ilk karakteri entropiye katkı sağlar.
4. **Etkin entropi:** `(uzunluk − desendeki fazlalık karakterler) × log2(havuz)`. Şifre doğrudan yaygın şifre listesindeyse entropi `log2(sıra + 2)` olur ve sonuç her zaman "Çok zayıf"tır.
5. **Seviye:** < 28 bit çok zayıf, < 36 zayıf, < 60 orta, < 80 güçlü, üzeri çok güçlü.
6. **Kırılma süresi:** Ortalama `2^entropi / 2` tahmin, saniyede 10¹⁰ tahmin yapan çevrim dışı bir saldırgan varsayımıyla.

Bu model bilinçli olarak basit ve şeffaftır; gerçek saldırganların sözlük ve kural tabanlı yöntemleri daha güçlü olabilir.

### Testler

```bash
dotnet test
```

xUnit testleri üretici, analizör, özetleme (RFC 7914 test vektörü dahil), argüman ayrıştırıcı ve komut çıktısını kapsar.

### Proje yapısı

```text
SifreAraci.sln
src/SifreAraci/          Konsol uygulaması
  Analysis/              Güç analizi
  Generation/            Şifre ve parola üretimi
  Hashing/               SHA-256 ve PBKDF2
  Cli/                   Argüman ayrıştırma, renkli çıktı, komutlar
  Resources/             Gömülü kelime ve yaygın şifre listeleri
tests/SifreAraci.Tests/  xUnit testleri
```

### Lisans

MIT Lisansı — ayrıntılar için [LICENSE](LICENSE) dosyasına bakın.

---

## English

### What it does

`SifreAraci` ("password tool") is a small, dependency-free .NET 8 command line tool. Its commands and output are in Turkish.

- **`uret`** (generate) — Creates cryptographically secure passwords with `RandomNumberGenerator`. Options control length (`-u`), count (`-a`), digits (`--rakamsiz` = no digits), symbols (`--sembolsuz` = no symbols) and removal of ambiguous characters (`--benzer-yok`). `--kelime` produces passphrases from an embedded list of ~300 common Turkish words (`-n` word count, `--ayirici` separator, `--buyuk` capitalize, `--sayi` append a number).
- **`kontrol <password>`** (check) — Strength analysis: entropy in bits, character classes, repeated and sequential characters, keyboard walks (`qwerty`, `asdf`, `1qaz` ...), lookup in an embedded top-200 common password list, estimated crack time and suggestions in Turkish. When no password is given it is read without echo, keeping it out of shell history.
- **`hash <text>`** — Shows the SHA-256 digest and a salted PBKDF2-HMAC-SHA256 hash with an explanation (`-i` iterations, `--tuz` Base64 salt).
- **`yardim`** (help) — Lists all commands and options.

Output is colored; colors are disabled when output is redirected or `NO_COLOR` is set.

### Requirements

- .NET 8 SDK

### Run

```bash
dotnet run --project src/SifreAraci -- uret
```

### Examples

```text
$ dotnet run --project src/SifreAraci -- uret -u 20 -a 2 --benzer-yok
Rastgele şifre (20 karakter)
  _CBpCiBsg3exLyYLj*5]
  !h%+B/8yVgeX!#7PjZn5
  Karakter havuzu:      77
  Entropi:              125.3 bit

$ dotnet run --project src/SifreAraci -- uret --kelime --buyuk --sayi
Kelime tabanlı parola (6 kelime, 296 kelimelik liste)
  Bina-Vadi-Tandır-Sofra-Öğretmen-Leylek-14
  Entropi:              55.7 bit

$ dotnet run --project src/SifreAraci -- kontrol password
Şifre analizi
  Güç:                  [#----] Çok zayıf
  Uzunluk:              8
  Karakter sınıfları:   küçük harf
  Havuz büyüklüğü:      26
  Ham entropi:          37.6 bit
  Etkin entropi:        1.6 bit
  Tahmini kırılma:      anında
  Yaygın şifre:         EVET
  ...

$ dotnet run --project src/SifreAraci -- hash merhaba -i 1000 --tuz AAAAAAAAAAAAAAAAAAAAAA==
SHA-256
  4c6bcdd55f3153e1939669ab1ec039e4059174dc25abdfcb2f58868849b4d61b
  ...
PBKDF2-HMAC-SHA256
  Saklama biçimi:       pbkdf2-sha256$1000$AAAAAAAAAAAAAAAAAAAAAA==$x6ly6qPxdVs8OjQOUO9j6I5TZFZtV+v/uQjBMfGjA0g=
```

### How strength is computed

1. **Pool size** — sum of the classes present: lowercase 26, uppercase 26, digits 10, symbols 33, Turkish letters 12, other Unicode 100.
2. **Raw entropy** — `length × log2(pool)`.
3. **Patterns** — runs of 3+ identical characters, 3+ sequential characters (ascending or descending), 4+ keyboard walks (US-QWERTY and Turkish-Q rows, diagonals such as `1qaz2wsx`, both directions) and common passwords embedded in the input. Only the first character of each pattern contributes entropy.
4. **Effective entropy** — `(length − redundant pattern characters) × log2(pool)`. An exact match in the common list gets `log2(rank + 2)` bits and is always rated very weak.
5. **Level** — < 28 bits very weak, < 36 weak, < 60 fair, < 80 strong, otherwise very strong.
6. **Crack time** — `2^entropy / 2` guesses on average at 10¹⁰ guesses per second (offline attack against a fast hash).

The model is intentionally simple and transparent; real attackers using dictionaries and mangling rules may do better.

### Tests

```bash
dotnet test
```

The xUnit suite covers the generator, the analyzer, hashing (including an RFC 7914 PBKDF2 test vector), argument parsing and command output.

### License

MIT License. See [LICENSE](LICENSE).
