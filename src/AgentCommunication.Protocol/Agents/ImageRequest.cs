namespace AgentCommunication.Protocol.Agents;

/// <summary>Завантажити зображення з повідомлення групи (X52).</summary>
public sealed record class ImageRequest
{
    public required AgentSession Session { get; init; }
    public required long MessageId { get; init; }
}
