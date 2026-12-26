namespace AgentCommunication.Domain.Messages;

/// <summary>Вкладення повідомлення. Назви файла тут немає навмисно: це чужий текст, і він нікому не потрібен (A5).</summary>
public sealed record class MessageAttachment
{
    public required AttachmentKind Kind { get; init; }
    public long SizeBytes { get; init; }
    /// <summary>Однаковий у зображень, надісланих одним альбомом: підпис має лише одне з них.</summary>
    public long? AlbumId { get; init; }
    /// <summary>Голосове, розшифроване Telegram; null — не розшифровувалося або не вдалося (X54).</summary>
    public string? Transcript { get; init; }
}
