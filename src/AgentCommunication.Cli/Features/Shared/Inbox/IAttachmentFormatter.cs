using AgentCommunication.Domain.Messages;
using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Cli.Features.Shared.Inbox;

/// <summary>Рядки утиліти про вкладення повідомлення; чужого тексту в них немає (A5).</summary>
internal interface IAttachmentFormatter
{
    /// <summary>Усі повідомлення виводу потрібні, щоб позначити зображення одного альбому.</summary>
    public IReadOnlyList<string> BuildLines(GroupMessage message, IReadOnlyList<InboxMessage> shown, string sessionId);
}
