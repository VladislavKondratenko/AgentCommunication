namespace AgentCommunication.Telegram;

/// <summary>Зображення якого повідомлення завантажити.</summary>
public sealed record class ImageQuery
{
    public required long GroupId { get; init; }
    public required long MessageId { get; init; }
}
