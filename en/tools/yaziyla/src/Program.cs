using Yaziyla;

const string Usage = """
    usage: yaziyla [options] AMOUNT...
           yaziyla [options] < amounts.txt

    Writes money amounts out in Turkish words, the way invoices and cheques need them.

      1250,50     -> Yalnız bin iki yüz elli Türk lirası elli kuruş
      1.250,50    Turkish notation is accepted, and so is 1250.50

    options:
      -c, --currency CODE   TRY (default), USD or EUR
      -j, --joined          no spaces between number words (binikiyüzelli), for cheques
      -u, --upper           upper case (YALNIZ BİN ...)
      -n, --no-prefix       leave out "Yalnız"
      -h, --help            show this help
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
                Console.Error.WriteLine("yaziyla: --currency needs TRY, USD or EUR");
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

// With no amounts on the command line, read one per line from stdin.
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
        Console.Error.WriteLine($"yaziyla: not a valid amount: {text}");
        status = 1;
        continue;
    }
    Console.WriteLine(AmountInWords.Money(amount, currency, options));
}
return status;
