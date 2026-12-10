using System.Text;
using Butce.Cli;

Console.OutputEncoding = Encoding.UTF8;
return new App(Output.ForConsole(), () => DateOnly.FromDateTime(DateTime.Today)).Run(args);
