using CSharpStyleCheck.Checks;
using CSharpStyleCheck.Reporting;
using CSharpStyleCheck.Sources;

namespace CSharpStyleCheck.Cli;

/// <summary>Точка входу без прив'язки до консолі: код виходу 0 — знахідок немає, 1 — є, 2 — помилка аргументів.</summary>
internal static class StyleCheckApplication
{
    private const int ExitClean = 0;
    private const int ExitFindings = 1;
    private const int ExitUsageError = 2;

    public static int Run(IReadOnlyList<string> arguments, TextWriter output, TextWriter error)
    {
        CommandLineOptions options = CommandLineParser.Parse(arguments);
        if (options.Error is not null)
        {
            error.WriteLine($"Помилка: {options.Error}");
            return ExitUsageError;
        }

        IReadOnlyList<string> files = SourceFileCollector.Collect(options.Paths);
        StyleRunner runner = new(CheckCatalog.ListAll());
        List<Finding> findings = runner.Run(files, Directory.GetCurrentDirectory());
        foreach (string line in FindingFormatter.Format(findings, options.Summary))
        {
            output.WriteLine(line);
        }

        return findings.Count == 0 ? ExitClean : ExitFindings;
    }
}
