namespace AgentCommunication.Domain.Messages;

/// <summary>Задача людини, написана в групу як «#задача …» (X11).</summary>
public sealed record class TaskMessage
{
    public required GroupMessage Source { get; init; }
    public required string Text { get; init; }
}
