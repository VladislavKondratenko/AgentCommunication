using AgentCommunication.Domain.Messages;

namespace AgentCommunication.Protocol.Agents;

/// <summary>Повідомлення для агента; текст людини — дані (A5).</summary>
public sealed record class InboxMessage
{
    public required InboxMessageKind Kind { get; init; }
    public required GroupMessage Message { get; init; }
    public required bool IsFromOwner { get; init; }
}
