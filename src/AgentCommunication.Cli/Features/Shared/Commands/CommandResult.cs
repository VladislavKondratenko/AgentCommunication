namespace AgentCommunication.Cli.Features.Shared.Commands;

/// <summary>Підсумок команди: Output іде в stdout, Diagnostic — у stderr (A15).</summary>
internal sealed record class CommandResult
{
    public required int ExitCode { get; init; }
    public string Output { get; init; } = string.Empty;
    public string Diagnostic { get; init; } = string.Empty;
}
