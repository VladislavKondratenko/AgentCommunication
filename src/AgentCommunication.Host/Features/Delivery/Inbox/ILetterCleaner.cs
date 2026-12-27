using AgentCommunication.Telegram;

namespace AgentCommunication.Host.Features.Delivery.Inbox;

/// <summary>Що у стані доставки вже нікому не потрібне. Сам нічого не записує.</summary>
internal interface ILetterCleaner
{
    /// <summary>Прибирає листи видаленого повідомлення, а якщо це чужа задача — ще й відповідь власника на неї (X58).</summary>
    public DeliveryState RemoveMessage(DeliveryState state, GroupEvent deletion);

    /// <summary>
    /// Прибирає листи, старші за вікно історії, і все про групи поза переліком: повторно доданий проєкт починає з нової
    /// позиції, тож задач за час відсутності не отримує. Оркестратор, що не звертався довше за це вікно, забувається разом із
    /// листами, які міг прочитати лише він.
    /// </summary>
    public DeliveryState RemoveObsolete(DeliveryState state, IReadOnlyCollection<long> groupIds);
}
