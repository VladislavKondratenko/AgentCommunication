namespace CSharpStyleCheck.Cli;

internal sealed record class CommandLineOptions
{
    public required IReadOnlyList<string> Paths { get; init; }
    public required bool Summary { get; init; }
    public string? Error { get; init; }
}
