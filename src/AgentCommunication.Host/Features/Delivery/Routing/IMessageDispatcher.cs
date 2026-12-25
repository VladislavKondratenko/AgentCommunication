using AgentCommunication.Host.Features.Delivery.Inbox;

namespace AgentCommunication.Host.Features.Delivery.Routing;

/// <summary>Розкладає повідомлення групи по скриньках; із уже оброблених лише оновлює непрочитані листи.</summary>
internal interface IMessageDispatcher
{
    public ValueTask DispatchAsync(MessageBatch batch, CancellationToken cancellationToken);
}
