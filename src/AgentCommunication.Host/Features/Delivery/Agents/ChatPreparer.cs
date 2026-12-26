using AgentCommunication.Host.Features.Claims;
using AgentCommunication.Host.Features.Delivery.Inbox;
using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Host.Features.Delivery.Agents;

internal sealed class ChatPreparer : IChatPreparer
{
    private readonly IAgentChatFinder _chatFinder;
    private readonly IConnectionWaiter _connectionWaiter;
    private readonly IChatInbox _inbox;
    private readonly IChatActivity _activity;

    public ChatPreparer(
        IAgentChatFinder chatFinder, IConnectionWaiter connectionWaiter, IChatInbox inbox, IChatActivity activity)
    {
        _chatFinder = chatFinder;
        _connectionWaiter = connectionWaiter;
        _inbox = inbox;
        _activity = activity;
    }

    public async ValueTask<AgentChat> GetChatAsync(AgentSession session, CancellationToken cancellationToken)
    {
        AgentChat chat = await _chatFinder.GetChatAsync(session, cancellationToken);
        _activity.AddSighting(chat, session.Link);
        return chat;
    }

    public async ValueTask<AgentChat> PrepareChatAsync(AgentSession session, CancellationToken cancellationToken)
    {
        AgentChat chat = await GetChatAsync(session, cancellationToken);
        await _connectionWaiter.WaitConnectionAsync(cancellationToken);
        await _inbox.RegisterChatAsync(chat, cancellationToken);
        return chat;
    }
}
