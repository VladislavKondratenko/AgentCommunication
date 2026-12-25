using System.Text;
using CSharpStyleCheck.Cli;

namespace CSharpStyleCheck;

internal static class Program
{
    private static int Main(string[] args)
    {
        // Українські повідомлення — в UTF-8 без BOM незалежно від кодування консолі Windows.
        Console.OutputEncoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
        return StyleCheckApplication.Run(args, Console.Out, Console.Error);
    }
}
