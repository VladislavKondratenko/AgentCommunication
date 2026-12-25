namespace AgentCommunication.Cli.Features.Hooks.Contract;

/// <summary>Відповідь хука Claude Code. Полів із рішеннями немає навмисно: хук лише додає контекст (X29).</summary>
internal sealed record class HookOutput
{
    public required HookSpecificOutput HookSpecificOutput { get; init; }
}
