using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Delivery.Inbox;
using AgentCommunication.Host.Resources;

namespace AgentCommunication.Host.Features.Delivery.Unanswered;

internal sealed class NoticeTextBuilder : INoticeTextBuilder
{
    private readonly IReachableChats _reachableChats;

    public NoticeTextBuilder(IReachableChats reachableChats)
    {
        _reachableChats = reachableChats;
    }

    public string BuildText(GroupMessage task)
    {
        // Чати цього комп'ютера чужої задачі не отримують, тож їхня кількість про неї нічого не каже (X57).
        if (task.Addressee is MessageAddressee.Other)
        {
            return Texts.Delivery_TaskUnansweredByOther;
        }

        return _reachableChats.CountChats(task.GroupId) == 0
            ? Texts.Delivery_TaskWithoutChat
            : Texts.Delivery_TaskUnconfirmed;
    }
}
