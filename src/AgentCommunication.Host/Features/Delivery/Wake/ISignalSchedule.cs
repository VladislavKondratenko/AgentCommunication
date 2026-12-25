using AgentCommunication.Host.Features.Delivery.Inbox;

namespace AgentCommunication.Host.Features.Delivery.Wake;

/// <summary>
/// Коли чатові час на сигнал (X43): поки він не прочитав листів, про які вже знає, нового немає, лише одне нагадування.
/// Пам'ятає надіслане, сам нічого не надсилає. Одночасні виклики не підтримуються.
/// </summary>
internal interface ISignalSchedule
{
    /// <summary><c>null</c> — сигналити нема про що або ще зарано.</summary>
    public WakeSignal? FindDueSignal(ChatMail mail);
    public void AddSent(WakeSignal signal);

    /// <summary>Забуває давні сигнали чатам, яких немає в переліку.</summary>
    public void RemoveClosedChats(IReadOnlyList<ReachableChat> openChats);
}
