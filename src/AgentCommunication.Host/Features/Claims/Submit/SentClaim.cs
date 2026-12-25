using AgentCommunication.Domain.Claims;

namespace AgentCommunication.Host.Features.Claims.Submit;

/// <summary>Щойно надіслана заявка, перетини якої ще невідомі.</summary>
internal sealed record class SentClaim
{
    public required long Id { get; init; }
    public required AgentChat Chat { get; init; }
    public required ClaimDetails Details { get; init; }
}
