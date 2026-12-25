namespace CSharpStyleCheck.Cli;

/// <summary>Розбір аргументів: шляхи (файли чи теки) і прапорець `--summary`.</summary>
internal static class CommandLineParser
{
    private const string SummaryFlag = "--summary";
    private const string OptionPrefix = "--";

    public static CommandLineOptions Parse(IReadOnlyList<string> arguments)
    {
        List<string> paths = [];
        bool summary = false;
        string? error = null;
        foreach (string argument in arguments)
        {
            if (argument == SummaryFlag)
            {
                summary = true;
            }
            else if (argument.StartsWith(OptionPrefix, StringComparison.Ordinal))
            {
                error ??= $"невідомий параметр {argument}";
            }
            else
            {
                paths.Add(argument);
            }
        }

        error ??= FindPathError(paths);
        return new CommandLineOptions { Paths = paths, Summary = summary, Error = error };
    }

    private static string? FindPathError(IReadOnlyList<string> paths)
    {
        if (paths.Count == 0)
        {
            return "не вказано жодного шляху";
        }

        string? missing = paths.FirstOrDefault(path => File.Exists(path) is false && Directory.Exists(path) is false);
        return missing is null ? null : $"шлях не існує: {missing}";
    }
}
