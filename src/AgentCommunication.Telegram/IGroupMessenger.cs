using AgentCommunication.Domain.Messages;

namespace AgentCommunication.Telegram;

/// <summary>Читання й надсилання в межах білого списку й ліміту (A13).</summary>
public interface IGroupMessenger
{
    public ValueTask<IReadOnlyList<GroupMessage>> ReadHistoryAsync(HistoryQuery query, CancellationToken cancellationToken);
    public ValueTask<GroupMessage> SendAsync(OutgoingMessage message, CancellationToken cancellationToken);
}
