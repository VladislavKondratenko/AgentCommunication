namespace AgentCommunication.Protocol.Agents;

/// <summary>Надіслати в групу зображення з підписом (X53).</summary>
public sealed record class SendImageRequest
{
    public required AgentSession Session { get; init; }
    /// <summary>Повний шлях.</summary>
    public required string FilePath { get; init; }
    public required string Caption { get; init; }
    public long? ReplyToId { get; init; }
}
