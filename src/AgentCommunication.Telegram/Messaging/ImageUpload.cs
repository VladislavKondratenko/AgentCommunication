using AgentCommunication.Telegram.Gateway;

namespace AgentCommunication.Telegram.Messaging;

/// <summary>Передане зображення разом зі з'єднанням, у якому ним можна скористатися.</summary>
internal sealed record class ImageUpload : IUploadedImage
{
    public required ITelegramGateway Gateway { get; init; }
    public required UploadedImage Image { get; init; }
}
