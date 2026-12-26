using AgentCommunication.Host.Features.Claims;
using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Host.Features.Delivery.Inbox;

/// <summary>Чати, яким фоновий процес може подати сигнал, і сповіщення для нього, що доставка змінилася (X43).</summary>
internal interface IReachableChats
{
    /// <summary>
    /// Записує звернення чату. Без каналу чат більше не досяжний: старий канал міг уже не діяти. Інші сесії з тією самою
    /// адресою зникають в усіх групах: після /clear той самий процес Claude Code веде вже новий чат, а старого немає.
    /// </summary>
    public void UpdateLink(AgentChat chat, SessionLink? link);

    /// <summary>
    /// Повертає чати, збережені перед оновленням (X55), з їхнім часом звернення. Чат, що вже звернувся сам, важливіший,
    /// зокрема інша сесія з тією самою адресою.
    /// </summary>
    public void RestoreChats(IReadOnlyList<ReachableChat> chats);

    /// <summary>
    /// Канал не відповів. Друга невдача поспіль прибирає його, якщо чат не встиг дати новий. Одночасні спроби, розпочаті з
    /// тим самим записом чату, — одна невдача.
    /// </summary>
    public void AddFailure(ReachableChat chat);

    /// <summary>Канал відповів: попередні невдачі більше не рахуються.</summary>
    public void ResetFailures(ReachableChat chat);

    /// <summary>Прибирає канали груп, яких немає в переліку.</summary>
    public void RemoveOtherGroups(IReadOnlyCollection<long> groupIds);
    public bool IsReachable(AgentChat chat);

    /// <summary>
    /// Чи дав новий чат ту саму адресу каналу, яку востаннє мав попередній: це той самий процес Claude Code після /clear.
    /// </summary>
    public bool IsSuccessor(AgentChat previous, AgentChat chat);
    public int CountChats(long groupId);
    public IReadOnlyList<ReachableChat> GetAll();

    /// <summary>Чати групи: першим — той, що звертався останнім.</summary>
    public IReadOnlyList<ReachableChat> FindInGroup(long groupId);

    /// <summary>Завершиться з наступною зміною; брати до перевірки листів, щоб не проґавити зміну між ними.</summary>
    public Task GetNextChange();
    public void PublishChange();
}
