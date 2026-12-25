namespace AgentCommunication.Domain.Connection;

/// <summary>Група зі списку людини; показується лише у вікні (X20).</summary>
public sealed record class GroupSummary
{
    public required long Id { get; init; }
    public required string Title { get; init; }
    public required int MemberCount { get; init; }
    public required bool IsSupergroup { get; init; }
}
