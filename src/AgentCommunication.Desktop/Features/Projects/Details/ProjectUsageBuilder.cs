using AgentCommunication.Domain.Projects;

namespace AgentCommunication.Desktop.Features.Projects.Details;

internal sealed class ProjectUsageBuilder : IProjectUsageBuilder
{
    // Макет X22: попереджаємо, коли використано 90 % ліміту.
    private const int WarningPercent = 90;
    private const int WholePercent = 100;

    public ProjectUsage Build(ProjectSummary project)
    {
        int capacity = project.DailyLimit + project.ExtraToday;
        bool isLimitReached = project.SentToday >= capacity;
        bool isNearLimit = project.SentToday * WholePercent >= capacity * WarningPercent;

        ProjectUsageState state = project switch
        {
            { IsPaused: true } => ProjectUsageState.Paused,
            _ when isLimitReached => ProjectUsageState.LimitReached,
            _ when isNearLimit => ProjectUsageState.NearLimit,
            _ => ProjectUsageState.Working,
        };

        return new()
        {
            State = state,
            SentCount = project.SentToday,
            Capacity = capacity,
            LeftCount = Math.Max(0, capacity - project.SentToday),
            IsNearLimit = isNearLimit,
        };
    }
}
