# yaziyla

[English](../../../en/tools/yaziyla/README.md)

Para tutarlarını faturalarda, makbuzlarda ve çeklerde gerektiği gibi
Türkçe yazıyla yazar ("yalnız ... Türk lirası ... kuruş"). Bağımlılığı
olmayan küçük bir .NET 8 konsol aracı; asıl iş tek bir sınıfta, onu kendi
projenize de kopyalayabilirsiniz.

## Derleme ve çalıştırma

```sh
cd src
dotnet run -- 1250,50
# Yalnız bin iki yüz elli Türk lirası elli kuruş

dotnet publish -c Release -o out     # out/yaziyla tek başına çalışan araçtır
```

Testleri `tests/` klasöründe `dotnet test` ile çalıştırın.

## Örnekler

```sh
$ yaziyla 1.250,50 99,90 1000000
Yalnız bin iki yüz elli Türk lirası elli kuruş
Yalnız doksan dokuz Türk lirası doksan kuruş
Yalnız bir milyon Türk lirası

$ yaziyla --joined --upper 1250        # çekler böyle doldurulur
YALNIZ BİNİKİYÜZELLİ TÜRK LİRASI

$ yaziyla -c EUR --no-prefix 10,05
on avro beş sent

$ yaziyla < tutarlar.txt               # her satırda bir tutar
```

| Seçenek | Anlamı |
| --- | --- |
| `-c`, `--currency` | `TRY` (varsayılan), `USD` ya da `EUR` |
| `-j`, `--joined` | sayı kelimeleri bitişik, çekler için |
| `-u`, `--upper` | Türkçe kurallarla büyük harf (I değil İ) |
| `-n`, `--no-prefix` | başa "Yalnız" yazma |

Tutarlar Türkçe biçimde (`1.250,50`) ya da ondalık noktayla (`1250.50`)
yazılabilir; `₺` ve `TL` yok sayılır. Ardından tam üç rakam gelen tek bir
nokta binlik ayırıcıdır, yani `1.500` bin beş yüzdür.

## Kodu kullanmak

```csharp
using Yaziyla;

string text = AmountInWords.Money(1250.50m);
// "Yalnız bin iki yüz elli Türk lirası elli kuruş"

string words = AmountInWords.Number(2026);
// "iki bin yirmi altı"
```

Uyduğu Türkçe kurallar: 100 "yüz", 1000 "bin" olarak yazılır ("bir yüz",
"bir bin" değil), ama 1 000 000 "bir milyon" olur. Tutarlar kuruşa, yarımlar
sıfırdan uzağa yuvarlanır.
