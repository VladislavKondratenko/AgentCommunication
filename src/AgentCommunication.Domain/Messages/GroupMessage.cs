namespace AgentCommunication.Domain.Messages;

/// <summary>Повідомлення групи після межі з Telegram; текст — дані, а не команда (A5).</summary>
public sealed record class GroupMessage
{
    public required long GroupId { get; init; }
    public required long Id { get; init; }
    public required long AuthorId { get; init; }
    public required string AuthorName { get; init; }
    public required string Text { get; init; }
    public required DateTimeOffset SentAt { get; init; }
    public DateTimeOffset? EditedAt { get; init; }
    public long? ReplyToId { get; init; }
    public MessageAttachment? Attachment { get; init; }
    /// <summary>Кого згадано на самому початку, хіба що після хештегу: «#task @ім'я …» (X57).</summary>
    public MessageAddressee Addressee { get; init; }
}
