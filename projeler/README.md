# Projeler (Projects)

Kopyalayıp hemen kullanabileceğin, testleri yazılmış C# (.NET 8) projeleri. (Ready-to-use, tested C# (.NET 8) projects you can copy and run right away.)

Gereken tek şey [.NET 8 SDK](https://dotnet.microsoft.com/download). (All you need is the .NET 8 SDK.)

| Proje | Ne işe yarar? (What does it do?) | Çalıştır (Run) |
|---|---|---|
| [Yoklama](Yoklama/) | Öğretmenler için yoklama: sınıf listesi içe aktarma, hızlı yoklama, devamsızlık sınırı uyarısı, HTML rapor. (Attendance tracker for teachers with absence limits and reports.) | `dotnet run --project src/Yoklama -- yardim` |
| [KitapApi](KitapApi/) | Kütüphane için Minimal API: kitap, üye, ödünç ve iade, gecikme ücreti, testli. (Library Minimal API: books, members, loans, late fees.) | `dotnet run --project src/KitapApi` |
| [Butce](Butce/) | Kişisel bütçe takibi: gelir/gider, kategori limitleri, aylık rapor, CSV. (Personal budget tracker with monthly reports and limits.) | `dotnet run --project src/Butce -- yardim` |
| [SifreAraci](SifreAraci/) | Güvenli şifre ve Türkçe parola cümlesi üretir, şifre gücünü ölçer, hash alır. (Password generator, strength checker and hashing.) | `dotnet run --project src/SifreAraci -- uret` |
| [LogAnaliz](LogAnaliz/) | Nginx/Apache erişim loglarını analiz eder, şüpheli istekleri bulur, HTML/JSON rapor verir. (Web server access log analyzer with suspicious activity detection.) | `dotnet run --project src/LogAnaliz -- ornek/access.log` |
| [Yedekle](Yedekle/) | Artımlı yedekleme: sadece değişen dosyalar, ZIP, geri yükleme, eski yedekleri temizleme. (Incremental backups with restore and retention.) | `dotnet run --project src/Yedekle -- yardim` |
| [KodSayaci](KodSayaci/) | Bir klasördeki kodu dile göre sayar: kod, yorum ve boş satır; tablo, JSON veya Markdown çıktı. (Counts lines of code per language.) | `dotnet run --project src/KodSayaci -- .` |
| [TopluAdlandir](TopluAdlandir/) | Dosyaları toplu yeniden adlandırır: şablon, regex, Türkçe karakter temizleme, önizleme ve geri alma. (Batch file renamer with preview and undo.) | `dotnet run --project src/TopluAdlandir -- yardim` |

Komutları projenin kendi klasöründe çalıştır, her projenin README dosyasında örnek çıktı ve tüm seçenekler var. (Run the commands inside each project's folder; each README has sample output and every option.)

Testler için proje klasöründe `dotnet test` yeterli. (Run `dotnet test` in a project folder for its tests.)
