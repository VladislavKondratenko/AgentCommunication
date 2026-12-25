using AgentCommunication.Host.Features.Claims;

namespace AgentCommunication.Host.Features.Delivery.Inbox;

/// <summary>Чати, що зараз чекають на повідомлення, і сигнал, який їх будить.</summary>
internal interface IWaitingRoom
{
    public void Add(WaitingSeat seat);

    /// <summary>Будить решту: лист, призначений цьому чатові й не прочитаний ним, тепер може взяти інший.</summary>
    public void Remove(WaitingSeat seat);

    /// <summary>Припиняє очікування в групах, яких немає в переліку.</summary>
    public void RemoveOtherGroups(IReadOnlyCollection<long> groupIds);
    public bool HasSeat(WaitingSeat seat);
    public bool IsWaiting(AgentChat chat);

    /// <summary>Скільки чатів слухають групу; чат, що чекає двічі, — один слухач.</summary>
    public int CountChats(long groupId);

    /// <summary>Завершиться з наступним сигналом; брати до перевірки скриньки, щоб не проґавити лист між ними.</summary>
    public Task GetNextArrival();
    public void PublishArrival();
}
