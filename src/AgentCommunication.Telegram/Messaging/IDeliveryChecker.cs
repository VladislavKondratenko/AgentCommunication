using AgentCommunication.Domain.Messages;

namespace AgentCommunication.Telegram.Messaging;

/// <summary>Шукає в історії повідомлення, доля якого невідома (A13).</summary>
internal interface IDeliveryChecker
{
    /// <summary>Не знайдено або не вдалося перечитати — DomainException(DeliveryUnknown).</summary>
    public ValueTask<GroupMessage> FindSentAsync(SentMessageTrace trace, CancellationToken cancellationToken);
}
