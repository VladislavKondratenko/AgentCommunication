using TL;

namespace AgentCommunication.Telegram.Gateway;

/// <summary>Звідки завантажити перевірене вкладення.</summary>
internal sealed record class AttachmentSource
{
    public required InputFileLocationBase Location { get; init; }
    public required int DataCenterId { get; init; }
    /// <summary>Заявлений розмір; справжній перевіряє <see cref="AttachmentBuffer"/>.</summary>
    public required long SizeBytes { get; init; }
    public DateTimeOffset? EditedAt { get; init; }
}
