using AgentCommunication.Domain.Claims;

namespace AgentCommunication.Protocol.Agents;

/// <summary>Надіслана заявка й перетини, про які варто знати; утиліта нічого не забороняє (X29).</summary>
public sealed record class SubmitClaimResult
{
    public required long ClaimId { get; init; }
    public required bool AreOverlapsKnown { get; init; }
    public IReadOnlyList<ClaimOverlap> Overlaps { get; init; } = [];
}
