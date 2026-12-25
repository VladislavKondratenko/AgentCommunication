using AgentCommunication.Domain.Claims;
using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Claims.Sending;

namespace AgentCommunication.Host.Features.Claims.History;

internal sealed class ClaimCatalog : IClaimCatalog
{
    private readonly IGroupHistory _history;
    private readonly IClaimHistoryReader _claimReader;
    private readonly ISentMessageLog _sentMessages;
    private readonly TimeProvider _timeProvider;

    public ClaimCatalog(
        IGroupHistory history,
        IClaimHistoryReader claimReader,
        ISentMessageLog sentMessages,
        TimeProvider timeProvider)
    {
        _history = history;
        _claimReader = claimReader;
        _sentMessages = sentMessages;
        _timeProvider = timeProvider;
    }

    public IReadOnlyList<Claim> GetOwnClaims(AgentChat chat)
    {
        IReadOnlyList<GroupMessage> messages = _history.GetLoadedMessages(chat.GroupId);
        IReadOnlySet<long> ownIds = _sentMessages.FindClaimIds(chat);
        return [.. FindActiveClaims(messages).Where(x => ownIds.Contains(x.Id))];
    }

    public async ValueTask<IReadOnlyList<Claim>> GetActiveClaimsAsync(long groupId, CancellationToken cancellationToken)
    {
        IReadOnlyList<GroupMessage> messages = await _history.GetMessagesAsync(groupId, cancellationToken);
        return FindActiveClaims(messages);
    }

    public async ValueTask<IReadOnlyList<Claim>> FetchActiveClaimsAsync(
        long groupId, CancellationToken cancellationToken)
    {
        IReadOnlyList<GroupMessage> messages = await _history.FetchMessagesAsync(groupId, cancellationToken);
        return FindActiveClaims(messages);
    }

    private IReadOnlyList<Claim> FindActiveClaims(IReadOnlyList<GroupMessage> messages)
    {
        IReadOnlyList<Claim> claims = _claimReader.Read(messages, _timeProvider.GetUtcNow());
        return [.. claims.Where(x => x.Status is ClaimStatus.Active).OrderBy(x => x.Id)];
    }
}
