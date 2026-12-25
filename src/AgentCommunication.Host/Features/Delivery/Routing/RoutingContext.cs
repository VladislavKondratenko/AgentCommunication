using AgentCommunication.Domain.Claims;

namespace AgentCommunication.Host.Features.Delivery.Routing;

/// <summary>Що треба знати про групу, щоб визначити адресатів її повідомлень.</summary>
internal sealed record class RoutingContext
{
    public required long OwnerId { get; init; }
    public required IReadOnlyList<Claim> ActiveClaims { get; init; }
}
