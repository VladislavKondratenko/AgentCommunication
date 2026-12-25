namespace AgentCommunication.Desktop.Features.Projects.Details;

/// <summary>Витрата проєкту за сьогодні; Capacity — ліміт разом із доданим на сьогодні.</summary>
internal sealed record class ProjectUsage
{
    public required ProjectUsageState State { get; init; }
    public required int SentCount { get; init; }
    public required int Capacity { get; init; }
    public required int LeftCount { get; init; }
    public required bool IsNearLimit { get; init; }
    public bool IsWarning => State != ProjectUsageState.Working;
}
