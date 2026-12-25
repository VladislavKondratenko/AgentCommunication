using AgentCommunication.Host.Features.Claims;

namespace AgentCommunication.Host.Features.Delivery.Inbox;

/// <summary>Правила доставки: кому лист і чи не доставлено його раніше. Сам нічого не записує.</summary>
internal interface IDeliveryPlanner
{
    public DeliveryState RegisterChat(DeliveryState state, AgentChat chat);

    /// <summary>
    /// Новими листами стають лише повідомлення, новіші за позицію групи; перша поява групи лише задає позицію. Листи
    /// змінених і видалених повідомлень, яких ще не прочитали, оновлюються або зникають.
    /// </summary>
    public DeliveryState PlaceBatch(DeliveryState state, LetterBatch batch);

    /// <summary>Листи чату й задачі, адресата яких немає або він уже не чекає.</summary>
    public IReadOnlyList<Letter> FindLetters(DeliveryState state, AgentChat chat);
}
