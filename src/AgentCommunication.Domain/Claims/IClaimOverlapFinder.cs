namespace AgentCommunication.Domain.Claims;

/// <summary>Шукає всі перетини змісту заявки з активними заявками, від найранішої (X8).</summary>
public interface IClaimOverlapFinder
{
    public IReadOnlyList<ClaimOverlap> Find(ClaimDetails details, IReadOnlyList<Claim> activeClaims);
}
