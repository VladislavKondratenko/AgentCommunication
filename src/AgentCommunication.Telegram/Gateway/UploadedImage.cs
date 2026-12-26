using TL;

namespace AgentCommunication.Telegram.Gateway;

/// <summary>Байти вже в Telegram, але в групі їх ще немає. Вміст розуміє лише шлюз.</summary>
internal sealed record class UploadedImage
{
    public required InputMedia Media { get; init; }
}
