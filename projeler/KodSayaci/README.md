# KodSayaci

[Türkçe](#türkçe) | [English](#english)

## Türkçe

### Nedir?

KodSayaci, bir klasördeki kaynak kodu dile göre sayan küçük bir komut satırı aracıdır.
Her dosyanın satırlarını **kod**, **yorum** ve **boş** olarak ayırır ve sonucu sıralı bir
tablo, JSON ya da Markdown olarak yazdırır.

- Uzantıya göre 25'ten fazla dil tanır (C#, C, C++, Java, JavaScript, TypeScript, Go, Rust,
  Kotlin, Swift, Python, Shell, Ruby, SQL, Lua, HTML, XML, YAML ve diğerleri).
- C benzeri dillerde `//` ve `/* */`, Python/Shell gibi dillerde `#`, HTML/XML'de `<!-- -->`
  yorumlarını işler. Metin (string) içindeki yorum işaretlerini yorum saymaz.
- `bin`, `obj`, `node_modules` ve `.git` klasörlerini atlar; kök dizindeki `.gitignore`
  dosyasının basit kalıplarını (`*`, `?`, `**`, `/` ile başlayan ya da biten) dikkate alır.
- Dosyaları paralel okur. Çalışma zamanında hiçbir harici pakete ihtiyaç duymaz.

### Gereksinimler

- .NET 8 SDK

### Çalıştırma

```bash
dotnet run --project src/KodSayaci -- .
dotnet run --project src/KodSayaci -- /yol/proje --json
dotnet run --project src/KodSayaci -- . --markdown > SATIRLAR.md
```

### Örnek çıktı

```
--------------------------------------------
Language  Files  Code  Comment  Blank  Total
--------------------------------------------
C#            9   587       41    111    739
XML           2    32        0      7     39
--------------------------------------------
Total        11   619       41    118    778
--------------------------------------------
```

### Seçenekler

| Seçenek | Açıklama |
|:---|:---|
| `[yol]` | Taranacak klasör (varsayılan: bulunulan dizin) |
| `--json` | Sonucu JSON olarak yazar |
| `--markdown` | Sonucu README'ye eklenebilecek bir Markdown tablosu olarak yazar |
| `-h`, `--help` | Yardım metnini gösterir |

### Testler

```bash
dotnet test
```

Testler bellekteki örnek metinler ve geçici klasörler üzerinde çalışır.

### Lisans

MIT, ayrıntılar için [LICENSE](LICENSE) dosyasına bakın.

---

## English

### What is it?

KodSayaci ("code counter" in Turkish) is a small command-line tool that counts source lines
per language in a folder. Each line is classified as **code**, **comment** or **blank**, and
the result is printed as a sorted table, JSON or Markdown.

- Detects more than 25 languages by file extension (C#, C, C++, Java, JavaScript, TypeScript,
  Go, Rust, Kotlin, Swift, Python, Shell, Ruby, SQL, Lua, HTML, XML, YAML and more).
- Understands `//` and `/* */` in C-like languages, `#` in Python, shell and friends, and
  `<!-- -->` in HTML/XML. Comment markers inside string literals are not mistaken for comments.
- Skips `bin`, `obj`, `node_modules` and `.git`, and honours simple patterns from the root
  `.gitignore` (`*`, `?`, `**`, leading or trailing `/`).
- Reads files in parallel. No runtime package dependencies.

A line holding both code and a trailing comment counts as code. String literals are assumed
to close on the line they open; negated `.gitignore` patterns (`!`) are not supported.

### Requirements

- .NET 8 SDK

### Running

```bash
dotnet run --project src/KodSayaci -- .
dotnet run --project src/KodSayaci -- /path/to/project --json
dotnet run --project src/KodSayaci -- . --markdown > LINES.md
```

### Sample output

```
--------------------------------------------
Language  Files  Code  Comment  Blank  Total
--------------------------------------------
C#            9   587       41    111    739
XML           2    32        0      7     39
--------------------------------------------
Total        11   619       41    118    778
--------------------------------------------
```

With `--markdown`:

| Language | Files | Code | Comment | Blank | Total |
|:---|---:|---:|---:|---:|---:|
| C# | 9 | 587 | 41 | 111 | 739 |
| XML | 2 | 32 | 0 | 7 | 39 |
| **Total** | **11** | **619** | **41** | **118** | **778** |

### Options

| Option | Description |
|:---|:---|
| `[path]` | Folder to scan (default: current directory) |
| `--json` | Print the result as JSON |
| `--markdown` | Print a Markdown table, handy for README files |
| `-h`, `--help` | Show usage |

### Tests

```bash
dotnet test
```

The tests run against in-memory samples and temporary directories.

### License

MIT, see [LICENSE](LICENSE).
