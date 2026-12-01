# yaziyla

[Türkçe](../../../tr/araclar/yaziyla/README.md)

Writes money amounts out in Turkish words, the way invoices, receipts and
cheques need them ("yalnız ... Türk lirası ... kuruş"). A small .NET 8
console tool with no dependencies; the logic is one class you can also copy
into your own project.

## Build and run

```sh
cd src
dotnet run -- 1250,50
# Yalnız bin iki yüz elli Türk lirası elli kuruş

dotnet publish -c Release -o out     # out/yaziyla is a standalone tool
```

Run the tests with `dotnet test` in `tests/`.

## Examples

```sh
$ yaziyla 1.250,50 99,90 1000000
Yalnız bin iki yüz elli Türk lirası elli kuruş
Yalnız doksan dokuz Türk lirası doksan kuruş
Yalnız bir milyon Türk lirası

$ yaziyla --joined --upper 1250        # how cheques are filled in
YALNIZ BİNİKİYÜZELLİ TÜRK LİRASI

$ yaziyla -c EUR --no-prefix 10,05
on avro beş sent

$ yaziyla < amounts.txt                # one amount per line
```

| Option | Meaning |
| --- | --- |
| `-c`, `--currency` | `TRY` (default), `USD` or `EUR` |
| `-j`, `--joined` | number words without spaces, for cheques |
| `-u`, `--upper` | upper case with Turkish rules (İ, not I) |
| `-n`, `--no-prefix` | leave out "Yalnız" |

Amounts may be written the Turkish way (`1.250,50`) or with a decimal point
(`1250.50`); `₺` and `TL` are ignored. A single dot followed by exactly three
digits is a thousands separator, so `1.500` is one thousand five hundred.

## Using the code

```csharp
using Yaziyla;

string text = AmountInWords.Money(1250.50m);
// "Yalnız bin iki yüz elli Türk lirası elli kuruş"

string words = AmountInWords.Number(2026);
// "iki bin yirmi altı"
```

Turkish rules it follows: 100 is "yüz" and 1000 is "bin" (never "bir yüz",
"bir bin"), but 1 000 000 is "bir milyon". Amounts are rounded to kuruş,
halves away from zero.
