using AgentCommunication.Host.Features.Delivery.Inbox;

namespace AgentCommunication.Host.Features.Delivery.Handover;

/// <summary>
/// Відкриті чати на час оновлення (X55). Обидві дії не кидають винятків: без збережених чатів процес працює, вони лише
/// повернуться пізніше, коли звернуться самі.
/// </summary>
internal interface IChatHandoverStore
{
    /// <summary>
    /// Чекає не довше кількох секунд, а після скасування — зовсім не чекає. Без чатів стирає файл, що лишився раніше.
    /// </summary>
    public ValueTask SaveAsync(IReadOnlyList<ReachableChat> chats, CancellationToken cancellationToken);

    /// <summary>
    /// Збережене віддає один раз: файл стерто ще до розшифрування. Старе, пошкоджене чи чуже — порожній перелік. Шифр може
    /// тримати потік, доки людина не дозволить Keychain, тож скільки чекати, вирішує той, хто викликає.
    /// </summary>
    public ValueTask<IReadOnlyList<ReachableChat>> LoadOnceAsync(CancellationToken cancellationToken);
}
