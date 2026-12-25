using AgentCommunication.Domain.Claims;
using AgentCommunication.Host.Features.Claims.History;
using AgentCommunication.Host.Features.Claims.Sending;
using AgentCommunication.Protocol.Agents;
using Microsoft.Extensions.Logging;

namespace AgentCommunication.Host.Features.Claims.Submit;

internal sealed class OverlapReader : IOverlapReader
{
    private readonly IClaimCatalog _catalog;
    private readonly ISentMessageLog _sentMessages;
    private readonly IClaimOverlapFinder _overlapFinder;
    private readonly ILogger<OverlapReader> _logger;

    public OverlapReader(
        IClaimCatalog catalog,
        ISentMessageLog sentMessages,
        IClaimOverlapFinder overlapFinder,
        ILogger<OverlapReader> logger)
    {
        _catalog = catalog;
        _sentMessages = sentMessages;
        _overlapFinder = overlapFinder;
        _logger = logger;
    }

    public async ValueTask<SubmitClaimResult> ReadOverlapsAsync(SentClaim claim, CancellationToken cancellationToken)
    {
        IReadOnlyList<Claim> claims = await FetchClaimsAsync(claim, cancellationToken);
        // Прочитане без щойно надісланої заявки застаріле, тож і чужих заявок у ньому може бракувати.
        if (claims.Any(x => x.Id == claim.Id) is false)
        {
            return new() { ClaimId = claim.Id, AreOverlapsKnown = false };
        }

        IReadOnlySet<long> ownIds = _sentMessages.FindClaimIds(claim.Chat);
        IReadOnlyList<Claim> others = [.. claims.Where(x => ownIds.Contains(x.Id) is false)];
        return new()
        {
            ClaimId = claim.Id,
            AreOverlapsKnown = true,
            Overlaps = _overlapFinder.Find(claim.Details, others),
        };
    }

    private async ValueTask<IReadOnlyList<Claim>> FetchClaimsAsync(SentClaim claim, CancellationToken cancellationToken)
    {
        try
        {
            return await _catalog.FetchActiveClaimsAsync(claim.Chat.GroupId, cancellationToken);
        }
        catch (Exception exception) when (cancellationToken.IsCancellationRequested is false)
        {
            _logger.LogError(exception, "Заявку {ClaimId} надіслано, але історію не перечитано", claim.Id);
            return [];
        }
    }
}
