namespace AgentCommunication.Domain.Claims;

/// <summary>Перетин із чужою заявкою. Лише повідомляє: рішення за агентами (X29).</summary>
public sealed record class ClaimOverlap
{
    public required Claim Other { get; init; }
    public required IReadOnlyList<OverlapKind> Kinds { get; init; }
    public required IReadOnlyList<string> SharedItems { get; init; }
}
