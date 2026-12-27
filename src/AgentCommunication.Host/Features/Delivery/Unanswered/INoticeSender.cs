using AgentCommunication.Domain.Messages;

namespace AgentCommunication.Host.Features.Delivery.Unanswered;

/// <summary>Пише в групу відповіддю на задачу, що її ще ніхто не підтвердив.</summary>
internal interface INoticeSender
{
    /// <summary>Невдача лишається в журналі, а не стає помилкою: решта задач і груп від неї не залежать.</summary>
    public ValueTask TrySendAsync(GroupMessage task, CancellationToken cancellationToken);
}
