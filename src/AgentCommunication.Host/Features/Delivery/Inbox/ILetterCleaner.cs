using AgentCommunication.Host.Features.Claims;
using AgentCommunication.Telegram;

namespace AgentCommunication.Host.Features.Delivery.Inbox;

/// <summary>Що у стані доставки вже нікому не потрібне. Сам нічого не записує.</summary>
internal interface ILetterCleaner
{
    /// <summary>
    /// Прибирає листи видаленого повідомлення. Видалили чужу задачу — зникає й відповідь власника на неї, хіба що відповідь
    /// сама є задачею. Видалили відповідь — непрочитана чужа задача повертається (X58).
    /// </summary>
    public DeliveryState RemoveMessage(DeliveryState state, GroupEvent deletion);

    /// <summary>Прибирає прочитане чатом і запам'ятовує, на які чужі задачі він отримав відповідь власника (X58).</summary>
    public DeliveryState RemoveRead(DeliveryState state, IReadOnlyList<Letter> letters, AgentChat chat);

    /// <summary>
    /// Прибирає листи, старші за вікно історії, і все про групи поза переліком: повторно доданий проєкт починає з нової
    /// позиції, тож задач за час відсутності не отримує. Оркестратор, що не звертався довше за це вікно, забувається разом із
    /// листами, які міг прочитати лише він.
    /// </summary>
    public DeliveryState RemoveObsolete(DeliveryState state, IReadOnlyCollection<long> groupIds);
}
