namespace AgentCommunication.Host.Features.Claims.Sending;

/// <summary>Повідомлення, яке чат надсилає в групу свого проєкту.</summary>
internal sealed record class AgentPost
{
    public required AgentChat Chat { get; init; }
    public required string Text { get; init; }
    public required SentMessageKind Kind { get; init; }
    public long? ReplyToId { get; init; }
}
