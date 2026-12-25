using AgentCommunication.Domain.Connection;

namespace AgentCommunication.Telegram;

/// <summary>Перетворення звичайної групи на супергрупу: незворотне, лише для вікна й після згоди людини (X34).</summary>
public interface IGroupConverter
{
    /// <summary>
    /// Повертає нову супергрупу, а якщо групу вже перетворено — наявну. Доля запиту невідома —
    /// DomainException(DeliveryUnknown).
    /// </summary>
    public ValueTask<GroupSummary> ConvertGroupAsync(long groupId, CancellationToken cancellationToken);
}
