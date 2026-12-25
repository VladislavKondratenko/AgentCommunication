using AgentCommunication.Domain.Claims;

namespace AgentCommunication.Host.Features.Claims.Close;

/// <summary>Закриття заявки від імені чату.</summary>
internal sealed record class ClaimClosing
{
    public required AgentChat Chat { get; init; }
    public required long ClaimId { get; init; }
    public required ClaimClosingKind Kind { get; init; }
}
