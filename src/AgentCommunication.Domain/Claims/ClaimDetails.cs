namespace AgentCommunication.Domain.Claims;

/// <summary>Зміст заявки за форматом X7.</summary>
public sealed record class ClaimDetails
{
    public required string Summary { get; init; }
    public required IReadOnlyList<string> Zone { get; init; }
    public required string Branch { get; init; }
    public IReadOnlyList<string> Contracts { get; init; } = [];
    public IReadOnlyList<string> Decisions { get; init; } = [];
    public IReadOnlyList<string> RoadmapItems { get; init; } = [];
}
