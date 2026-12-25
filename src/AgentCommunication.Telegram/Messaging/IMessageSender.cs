using AgentCommunication.Domain.Messages;

namespace AgentCommunication.Telegram.Messaging;

/// <summary>Надсилає по одному: інакше два однакові тексти не розрізнити під час перевірки доставки.</summary>
internal interface IMessageSender
{
    public ValueTask<GroupMessage> SendAsync(OutgoingMessage message, CancellationToken cancellationToken);
}
