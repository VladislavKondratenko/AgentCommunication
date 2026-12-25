using AgentCommunication.Domain.Claims;

namespace AgentCommunication.Protocol.Agents;

/// <summary>Подати заявку.</summary>
public sealed record class SubmitClaimRequest
{
    public required AgentSession Session { get; init; }
    public required ClaimDetails Details { get; init; }
}
