namespace AgentCommunication.Domain.Messages;

/// <summary>Задача людини, написана в групу як «#task …» або «#задача …» (X11, X35).</summary>
public sealed record class TaskMessage
{
    public required GroupMessage Source { get; init; }
    public required string Text { get; init; }
}
