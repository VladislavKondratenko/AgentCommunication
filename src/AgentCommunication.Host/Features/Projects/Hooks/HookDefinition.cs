namespace AgentCommunication.Host.Features.Projects.Hooks;

/// <summary>Одна подія Claude Code і команда утиліти, яка її обробляє.</summary>
internal sealed record class HookDefinition
{
    public required string EventName { get; init; }
    public required string CommandName { get; init; }
    public string? Matcher { get; init; }
}
