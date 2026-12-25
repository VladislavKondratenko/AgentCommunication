namespace AgentCommunication.Protocol.Window;

/// <summary>Зміна параметрів пари; null — без змін.</summary>
public sealed record class ProjectChange
{
    public required string RepositoryName { get; init; }
    public int? DailyLimit { get; init; }
    public bool? IsPaused { get; init; }
    public long? GroupId { get; init; }
    public bool? AreHooksInstalled { get; init; }
}
