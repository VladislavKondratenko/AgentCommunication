namespace AgentCommunication.Protocol.Agents;

/// <summary>Завантажити зображення (X52) або файл (X59) з повідомлення групи; що саме — каже метод.</summary>
public sealed record class AttachmentRequest
{
    public required AgentSession Session { get; init; }
    public required long MessageId { get; init; }
}
