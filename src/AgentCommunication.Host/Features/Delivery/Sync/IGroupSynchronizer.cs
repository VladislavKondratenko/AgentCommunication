using AgentCommunication.Telegram;

namespace AgentCommunication.Host.Features.Delivery.Sync;

/// <summary>
/// Тримає історію й скриньки в ногу з групами. Дії однієї групи йдуть у порядку викликів, різні групи одна одну не
/// затримують; збій журналюється тут і назовні не виходить.
/// </summary>
internal interface IGroupSynchronizer
{
    /// <summary>Дочитує пропущене, якщо групі це ще потрібно.</summary>
    public ValueTask ReadMissedAsync(long groupId, CancellationToken cancellationToken);
    public ValueTask AcceptAsync(GroupEvent groupEvent, CancellationToken cancellationToken);

    /// <summary>Події могли загубитися: усі групи доведеться перечитати.</summary>
    public void Reset();
}
