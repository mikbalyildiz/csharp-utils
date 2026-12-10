using System.Text;
using SifreAraci.Cli;

Console.OutputEncoding = Encoding.UTF8;
if (!Console.IsInputRedirected)
{
    Console.InputEncoding = Encoding.UTF8;
}

var runner = new CommandRunner(
    ConsoleOutput.ForConsole(),
    new ConsoleOutput(Console.Error, !Console.IsErrorRedirected),
    SecretReader.Read);

return runner.Run(args);
