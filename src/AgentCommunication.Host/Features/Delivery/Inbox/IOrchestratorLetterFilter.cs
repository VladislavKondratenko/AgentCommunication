namespace AgentCommunication.Host.Features.Delivery.Inbox;

/// <summary>Які листи для оркестратора немає сенсу зберігати (X44). Саме нічого не записує.</summary>
internal interface IOrchestratorLetterFilter
{
    /// <summary>
    /// Прибирає листи групи без отримувача, новини про заявку, яку закрили раніше, ніж про неї прочитали, і новини понад
    /// найсвіжіші 20. Без змін повертає той самий об'єкт.
    /// </summary>
    public DeliveryState RemoveUnneeded(DeliveryState state, long groupId);
}
