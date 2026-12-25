using AgentCommunication.Domain.Claims;
using AgentCommunication.Host.Features.Claims;
using AgentCommunication.Host.Features.Claims.Close;
using AgentCommunication.Host.Features.Claims.History;
using AgentCommunication.Host.Features.Claims.Reply;
using AgentCommunication.Host.Features.Claims.Submit;
using AgentCommunication.Host.Features.Delivery.Inbox;
using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Host.Features.Delivery.Agents;

internal sealed class AgentHost : IAgentHost
{
    private readonly IAgentChatFinder _chatFinder;
    private readonly IConnectionWaiter _connectionWaiter;
    private readonly IClaimSubmitter _submitter;
    private readonly IClaimCloser _closer;
    private readonly IReplySender _replySender;
    private readonly IClaimCatalog _catalog;
    private readonly IChatInbox _inbox;
    private readonly IChatActivity _activity;

    public AgentHost(
        IAgentChatFinder chatFinder,
        IConnectionWaiter connectionWaiter,
        IClaimSubmitter submitter,
        IClaimCloser closer,
        IReplySender replySender,
        IClaimCatalog catalog,
        IChatInbox inbox,
        IChatActivity activity)
    {
        _chatFinder = chatFinder;
        _connectionWaiter = connectionWaiter;
        _submitter = submitter;
        _closer = closer;
        _replySender = replySender;
        _catalog = catalog;
        _inbox = inbox;
        _activity = activity;
    }

    public async ValueTask<SubmitClaimResult> SubmitClaimAsync(
        SubmitClaimRequest request, CancellationToken cancellationToken)
    {
        AgentChat chat = await PrepareChatAsync(request.Session, cancellationToken);
        return await _submitter.SubmitAsync(chat, request.Details, cancellationToken);
    }

    public async ValueTask CloseClaimAsync(CloseClaimRequest request, CancellationToken cancellationToken)
    {
        ClaimClosing closing = new()
        {
            Chat = await PrepareChatAsync(request.Session, cancellationToken),
            ClaimId = request.ClaimId,
            Kind = request.Kind,
        };
        await _closer.CloseAsync(closing, cancellationToken);
    }

    public async ValueTask SendReplyAsync(ReplyRequest request, CancellationToken cancellationToken)
    {
        AgentChat chat = await PrepareChatAsync(request.Session, cancellationToken);
        await _replySender.SendAsync(chat, request, cancellationToken);
    }

    public async ValueTask<IReadOnlyList<Claim>> GetActiveClaimsAsync(
        AgentSession session, CancellationToken cancellationToken)
    {
        AgentChat chat = await PrepareChatAsync(session, cancellationToken);
        return await _catalog.GetActiveClaimsAsync(chat.GroupId, cancellationToken);
    }

    // З'єднання тут не чекаємо: метод викликає хук на кожен запит людини.
    public async ValueTask<IReadOnlyList<Claim>> GetOwnClaimsAsync(
        AgentSession session, CancellationToken cancellationToken)
    {
        AgentChat chat = await GetChatAsync(session, cancellationToken);
        return _catalog.GetOwnClaims(chat);
    }

    public async ValueTask<IReadOnlyList<InboxMessage>> ReadNewMessagesAsync(
        AgentSession session, CancellationToken cancellationToken)
    {
        AgentChat chat = await GetChatAsync(session, cancellationToken);
        return await _inbox.ReadAsync(chat, cancellationToken);
    }

    public async ValueTask<IReadOnlyList<InboxMessage>> WaitMessagesAsync(
        AgentSession session, CancellationToken cancellationToken)
    {
        AgentChat? chat = await GetChatAsync(session, cancellationToken);
        while (chat is not null)
        {
            IReadOnlyList<InboxMessage> messages = await _inbox.WaitAsync(chat, cancellationToken);
            if (messages.Count > 0)
            {
                // Чат прокидається й береться до роботи, хоч чекати міг кілька годин.
                _activity.AddSighting(chat);
                return messages;
            }

            // Порожньо — групу проєкту змінили: чекаємо далі в новій, а без проєкту чекати вже нічого.
            chat = await _chatFinder.FindChatAsync(session, cancellationToken);
        }

        return [];
    }

    private async ValueTask<AgentChat> PrepareChatAsync(AgentSession session, CancellationToken cancellationToken)
    {
        AgentChat chat = await GetChatAsync(session, cancellationToken);
        await _connectionWaiter.WaitConnectionAsync(cancellationToken);
        await _inbox.RegisterChatAsync(chat, cancellationToken);
        return chat;
    }

    private async ValueTask<AgentChat> GetChatAsync(AgentSession session, CancellationToken cancellationToken)
    {
        AgentChat chat = await _chatFinder.GetChatAsync(session, cancellationToken);
        _activity.AddSighting(chat);
        return chat;
    }
}
