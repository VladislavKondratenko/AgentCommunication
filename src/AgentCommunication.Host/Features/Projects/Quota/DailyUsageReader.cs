using AgentCommunication.Host.Features.Projects.Storage;

namespace AgentCommunication.Host.Features.Projects.Quota;

internal sealed class DailyUsageReader : IDailyUsageReader
{
    private readonly TimeProvider _timeProvider;

    public DailyUsageReader(TimeProvider timeProvider)
    {
        _timeProvider = timeProvider;
    }

    public DailyUsage GetUsageToday(ProjectSettings project)
    {
        DateTimeOffset now = _timeProvider.GetLocalNow();
        DateOnly today = DateOnly.FromDateTime(now.DateTime);
        return project.Usage?.Date == today
            ? project.Usage
            : new DailyUsage { Date = today, SentCount = 0, ExtraCount = 0 };
    }
}
