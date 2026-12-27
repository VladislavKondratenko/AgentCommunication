using AgentCommunication.Domain.Messages;

namespace AgentCommunication.Host.Features.Delivery.Unanswered;

/// <summary>Чи відповів хтось на задачу: агент будь-кого з учасників або інша людина (X64).</summary>
internal interface ITaskAnswerFinder
{
    public bool HasAnswer(GroupMessage task, IReadOnlyList<GroupMessage> history);
}
