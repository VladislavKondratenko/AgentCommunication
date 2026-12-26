using AgentCommunication.Host.Features.Delivery.Inbox;
using AgentCommunication.Telegram;

namespace AgentCommunication.Host.Features.Delivery.Sync;

/// <summary>
/// Стирає тимчасові файли зображень, повідомлення яких змінили чи видалили (X52): інакше агент ще годину бачив би старе.
/// Збій журналюється тут і доставки не зупиняє.
/// </summary>
internal interface IChangedImageCleaner
{
    public ValueTask AcceptEventAsync(GroupEvent groupEvent, CancellationToken cancellationToken);

    /// <summary>Після розриву зв'язку подій про зміни немає: їх видно лише з порівняння з щойно прочитаною історією.</summary>
    public ValueTask AcceptHistoryAsync(MessageBatch history, CancellationToken cancellationToken);
}
