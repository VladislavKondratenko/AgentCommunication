using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Claims;
using AgentCommunication.Host.Features.Delivery.Inbox;
using AgentCommunication.Host.Resources;

namespace AgentCommunication.Host.Features.Delivery.Unanswered;

internal sealed class NoticeTextBuilder : INoticeTextBuilder
{
    private readonly IReachableChats _reachableChats;
    private readonly IChatInbox _inbox;

    public NoticeTextBuilder(IReachableChats reachableChats, IChatInbox inbox)
    {
        _reachableChats = reachableChats;
        _inbox = inbox;
    }

    public string BuildText(GroupMessage task)
    {
        // Чати цього комп'ютера чужої задачі не отримують, тож їхня кількість про неї нічого не каже (X57).
        if (task.Addressee is MessageAddressee.Other)
        {
            return Texts.Delivery_TaskUnansweredByOther;
        }

        // Прочитана чи ніколи не покладена у скриньку задача вже нікого не чекає, тож обіцяти цього не можна.
        if (_inbox.FindUnreadTask(task.GroupId, task.Id) is not Letter letter)
        {
            return Texts.Delivery_TaskNotWaiting;
        }

        if (IsForClosedOrchestrator(letter))
        {
            return Texts.Delivery_TaskWithoutOrchestrator;
        }

        return _reachableChats.CountChats(task.GroupId) == 0
            ? Texts.Delivery_TaskWithoutChat
            : Texts.Delivery_TaskUnconfirmed;
    }

    // Відповідь на повідомлення іншого відкритого чату належить йому, хоч би де був оркестратор (X44).
    private bool IsForClosedOrchestrator(Letter letter)
    {
        return _inbox.FindOrchestrator(letter.GroupId) is AgentChat orchestrator
            && letter.SessionId == orchestrator.SessionId
            && _reachableChats.IsReachable(orchestrator) is false;
    }
}
