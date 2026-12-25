using AgentCommunication.Domain.Claims;

namespace AgentCommunication.Protocol.Agents;

/// <summary>Дії, доступні агентові. Лімітів, паузи й білого списку тут немає навмисно (A10).</summary>
public interface IAgentHost
{
    public ValueTask<SubmitClaimResult> SubmitClaimAsync(SubmitClaimRequest request, CancellationToken cancellationToken);
    public ValueTask CloseClaimAsync(CloseClaimRequest request, CancellationToken cancellationToken);
    public ValueTask SendReplyAsync(ReplyRequest request, CancellationToken cancellationToken);
    public ValueTask<IReadOnlyList<Claim>> GetActiveClaimsAsync(AgentSession session, CancellationToken cancellationToken);
    public ValueTask<IReadOnlyList<Claim>> GetOwnClaimsAsync(AgentSession session, CancellationToken cancellationToken);
    public ValueTask<IReadOnlyList<InboxMessage>> ReadNewMessagesAsync(AgentSession session, CancellationToken cancellationToken);
    public ValueTask<IReadOnlyList<InboxMessage>> WaitMessagesAsync(AgentSession session, CancellationToken cancellationToken);
}
