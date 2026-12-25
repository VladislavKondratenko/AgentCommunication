namespace AgentCommunication.Cli.Features.Hooks.Contract;

/// <summary>Частина відповіді, що залежить від події.</summary>
internal sealed record class HookSpecificOutput
{
    public required string HookEventName { get; init; }
    public required string AdditionalContext { get; init; }
}
