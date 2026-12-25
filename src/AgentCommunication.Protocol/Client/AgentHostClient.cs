using AgentCommunication.Domain.Claims;
using AgentCommunication.Protocol.Agents;
using AgentCommunication.Protocol.Channel;

namespace AgentCommunication.Protocol.Client;

internal sealed class AgentHostClient : IAgentHost
{
    private readonly IChannelClient _client;

    public AgentHostClient(IChannelClient client)
    {
        _client = client;
    }

    public ValueTask<SubmitClaimResult> SubmitClaimAsync(SubmitClaimRequest request, CancellationToken cancellationToken)
    {
        return _client.GetAsync<SubmitClaimRequest, SubmitClaimResult>(
            ProtocolMethod.SubmitClaim,
            request,
            cancellationToken);
    }

    public ValueTask CloseClaimAsync(CloseClaimRequest request, CancellationToken cancellationToken)
    {
        return _client.ExecuteAsync(ProtocolMethod.CloseClaim, request, cancellationToken);
    }

    public ValueTask SendReplyAsync(ReplyRequest request, CancellationToken cancellationToken)
    {
        return _client.ExecuteAsync(ProtocolMethod.SendReply, request, cancellationToken);
    }

    public ValueTask<IReadOnlyList<Claim>> GetActiveClaimsAsync(AgentSession session, CancellationToken cancellationToken)
    {
        return _client.GetAsync<AgentSession, IReadOnlyList<Claim>>(
            ProtocolMethod.GetActiveClaims,
            session,
            cancellationToken);
    }

    public ValueTask<IReadOnlyList<Claim>> GetOwnClaimsAsync(AgentSession session, CancellationToken cancellationToken)
    {
        return _client.GetAsync<AgentSession, IReadOnlyList<Claim>>(
            ProtocolMethod.GetOwnClaims,
            session,
            cancellationToken);
    }

    public ValueTask<IReadOnlyList<InboxMessage>> ReadNewMessagesAsync(
        AgentSession session,
        CancellationToken cancellationToken)
    {
        return _client.GetAsync<AgentSession, IReadOnlyList<InboxMessage>>(
            ProtocolMethod.ReadNewMessages,
            session,
            cancellationToken);
    }

    public ValueTask<IReadOnlyList<InboxMessage>> WaitMessagesAsync(
        AgentSession session,
        CancellationToken cancellationToken)
    {
        return _client.GetAsync<AgentSession, IReadOnlyList<InboxMessage>>(
            ProtocolMethod.WaitMessages,
            session,
            cancellationToken);
    }
}
