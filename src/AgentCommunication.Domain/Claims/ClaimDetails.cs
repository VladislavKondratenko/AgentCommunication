namespace AgentCommunication.Domain.Claims;

/// <summary>Зміст заявки за форматом X7.</summary>
public sealed record class ClaimDetails
{
    public required string Summary { get; init; }

    /// <summary>Навіщо ця робота, для людей (X40). Порожній у заявках без нього, зокрема зі старіших версій.</summary>
    public string Context { get; init; } = string.Empty;
    public required IReadOnlyList<string> Zone { get; init; }
    public required string Branch { get; init; }
    public IReadOnlyList<string> Contracts { get; init; } = [];
    public IReadOnlyList<string> Decisions { get; init; } = [];
    public IReadOnlyList<string> RoadmapItems { get; init; } = [];
}
