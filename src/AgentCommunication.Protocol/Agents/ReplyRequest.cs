namespace AgentCommunication.Protocol.Agents;

/// <summary>Відповісти на повідомлення в групі проєкту.</summary>
public sealed record class ReplyRequest
{
    public required AgentSession Session { get; init; }
    public required long MessageId { get; init; }
    public required string Text { get; init; }
}
