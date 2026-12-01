using Yaziyla;

const string Usage = """
    kullanım: yaziyla [seçenekler] TUTAR...
              yaziyla [seçenekler] < tutarlar.txt

    Para tutarlarını faturalarda ve çeklerde gerektiği gibi Türkçe yazıyla yazar.

      1250,50     -> Yalnız bin iki yüz elli Türk lirası elli kuruş
      1.250,50    Türkçe yazım da 1250.50 da kabul edilir

    seçenekler:
      -c, --currency KOD    TRY (varsayılan), USD ya da EUR
      -j, --joined          sayı kelimeleri bitişik (binikiyüzelli), çekler için
      -u, --upper           büyük harf (YALNIZ BİN ...)
      -n, --no-prefix       başa "Yalnız" yazma
      -h, --help            bu yardımı göster
    """;

var options = new WordsOptions();
var currency = Currency.Try;
var amounts = new List<string>();

for (int i = 0; i < args.Length; i++)
{
    switch (args[i])
    {
        case "-h" or "--help":
            Console.WriteLine(Usage);
            return 0;
        case "-j" or "--joined":
            options = options with { Joined = true };
            break;
        case "-u" or "--upper":
            options = options with { Upper = true };
            break;
        case "-n" or "--no-prefix":
            options = options with { Prefix = false };
            break;
        case "-c" or "--currency":
            if (i + 1 >= args.Length || Currency.FromCode(args[i + 1]) is not { } found)
            {
                Console.Error.WriteLine("yaziyla: --currency için TRY, USD ya da EUR verin");
                return 2;
            }
            currency = found;
            i++;
            break;
        default:
            amounts.Add(args[i]);
            break;
    }
}

// Komut satırında tutar yoksa stdin'den her satırda bir tutar oku.
if (amounts.Count == 0)
{
    if (!Console.IsInputRedirected)
    {
        Console.Error.WriteLine(Usage);
        return 2;
    }
    string? line;
    while ((line = Console.In.ReadLine()) is not null)
    {
        if (!string.IsNullOrWhiteSpace(line))
            amounts.Add(line);
    }
}

int status = 0;
foreach (string text in amounts)
{
    if (!AmountInWords.TryParse(text, out decimal amount) || amount < 0 || amount > AmountInWords.MaxAmount)
    {
        Console.Error.WriteLine($"yaziyla: geçerli bir tutar değil: {text}");
        status = 1;
        continue;
    }
    Console.WriteLine(AmountInWords.Money(amount, currency, options));
}
return status;
