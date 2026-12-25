using AgentCommunication.Domain.Claims;

namespace AgentCommunication.Protocol.Agents;

/// <summary>Закрити власну заявку.</summary>
public sealed record class CloseClaimRequest
{
    public required AgentSession Session { get; init; }
    public required long ClaimId { get; init; }
    public required ClaimClosingKind Kind { get; init; }
}
