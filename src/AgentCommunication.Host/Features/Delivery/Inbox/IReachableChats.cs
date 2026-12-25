using AgentCommunication.Host.Features.Claims;
using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Host.Features.Delivery.Inbox;

/// <summary>Чати, яким фоновий процес може подати сигнал, і сповіщення для нього, що доставка змінилася (X43).</summary>
internal interface IReachableChats
{
    /// <summary>Записує звернення чату. Без каналу чат більше не досяжний: старий канал міг уже не діяти.</summary>
    public void UpdateLink(AgentChat chat, SessionLink? link);

    /// <summary>Прибирає канал, якщо чат не встиг дати новий.</summary>
    public void RemoveLink(ReachableChat chat);

    /// <summary>Прибирає канали груп, яких немає в переліку.</summary>
    public void RemoveOtherGroups(IReadOnlyCollection<long> groupIds);
    public bool IsReachable(AgentChat chat);
    public int CountChats(long groupId);
    public IReadOnlyList<ReachableChat> GetAll();

    /// <summary>Чати групи: першим — той, що звертався останнім.</summary>
    public IReadOnlyList<ReachableChat> FindInGroup(long groupId);

    /// <summary>Завершиться з наступною зміною; брати до перевірки листів, щоб не проґавити зміну між ними.</summary>
    public Task GetNextChange();
    public void PublishChange();
}
