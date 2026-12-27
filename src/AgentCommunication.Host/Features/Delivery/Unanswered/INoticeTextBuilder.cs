using AgentCommunication.Domain.Messages;

namespace AgentCommunication.Host.Features.Delivery.Unanswered;

/// <summary>Текст мовою CurrentUICulture: чому на задачу, мабуть, ще не відповіли. Позначку 🤖 додає межа.</summary>
internal interface INoticeTextBuilder
{
    public string BuildText(GroupMessage task);
}
