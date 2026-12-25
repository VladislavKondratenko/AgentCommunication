using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Cli.Features.Shared.Inbox;

/// <summary>Показує агентові повідомлення групи, відокремивши чужий текст (A5).</summary>
internal interface IInboxFormatter
{
    public string FormatMessages(IReadOnlyList<InboxMessage> messages, string sessionId);
}
