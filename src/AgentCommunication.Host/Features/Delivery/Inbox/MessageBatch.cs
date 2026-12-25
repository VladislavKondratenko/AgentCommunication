using AgentCommunication.Domain.Messages;

namespace AgentCommunication.Host.Features.Delivery.Inbox;

/// <summary>Повідомлення однієї групи, які треба розкласти по скриньках.</summary>
internal sealed record class MessageBatch
{
    public required long GroupId { get; init; }
    public required MessageBatchKind Kind { get; init; }
    public required IReadOnlyList<GroupMessage> Messages { get; init; }
}
