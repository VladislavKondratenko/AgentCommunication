using AgentCommunication.Telegram.Gateway;

namespace AgentCommunication.Telegram.Messaging;

/// <summary>За чим упізнати надіслане в історії, якщо відповіді Telegram не було.</summary>
internal sealed record class SentMessageTrace
{
    public required OutgoingMessage Message { get; init; }
    /// <summary>Null — повідомлення без зображення.</summary>
    public UploadedImage? Image { get; init; }
    /// <summary>Останнє повідомлення до надсилання: старіший такий самий текст — не наш.</summary>
    public required long PreviousId { get; init; }
    public required long AuthorId { get; init; }
}
