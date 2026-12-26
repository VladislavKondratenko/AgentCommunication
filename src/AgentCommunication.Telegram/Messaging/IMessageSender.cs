using AgentCommunication.Domain.Messages;

namespace AgentCommunication.Telegram.Messaging;

/// <summary>Надсилає по одному: інакше два однакові тексти не розрізнити під час перевірки доставки.</summary>
internal interface IMessageSender
{
    public ValueTask<IUploadedImage> UploadImageAsync(
        OutgoingMessage message, OutgoingImage image, CancellationToken cancellationToken);
    public ValueTask<GroupMessage> SendAsync(OutgoingMessage message, CancellationToken cancellationToken);
}
