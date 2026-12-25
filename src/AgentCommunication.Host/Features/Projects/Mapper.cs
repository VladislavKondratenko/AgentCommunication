using AgentCommunication.Domain.Projects;
using AgentCommunication.Host.Features.Projects.Storage;

namespace AgentCommunication.Host.Features.Projects;

internal static class Mapper
{
    public static ProjectSummary MapToSummary(this ProjectSettings project, DailyUsage usageToday)
    {
        return new()
        {
            RepositoryName = project.RepositoryName,
            Folder = project.Folder,
            GroupId = project.GroupId,
            GroupTitle = project.GroupTitle,
            DailyLimit = project.DailyLimit,
            ExtraToday = usageToday.ExtraCount,
            SentToday = usageToday.SentCount,
            IsPaused = project.IsPaused,
        };
    }
}
