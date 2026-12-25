namespace AgentCommunication.Telegram;

/// <summary>Повідомлення до надсилання; позначку агента додасть межа.</summary>
public sealed record class OutgoingMessage
{
    public required long GroupId { get; init; }
    public required string Text { get; init; }
    public long? ReplyToId { get; init; }
}
