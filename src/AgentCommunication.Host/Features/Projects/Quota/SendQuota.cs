using AgentCommunication.Domain.Errors;
using AgentCommunication.Host.Features.Projects.Storage;
using AgentCommunication.Host.Resources;
using AgentCommunication.Telegram;

namespace AgentCommunication.Host.Features.Projects.Quota;

internal sealed class SendQuota : ISendQuota
{
    private readonly IProjectStore _store;
    private readonly IDailyUsageReader _usageReader;

    public SendQuota(IProjectStore store, IDailyUsageReader usageReader)
    {
        _store = store;
        _usageReader = usageReader;
    }

    public void CheckCanSend(long groupId)
    {
        IReadOnlyList<ProjectSettings> projects = _store.GetProjects();
        ProjectSettings project = GetProject(projects, groupId);
        DailyUsage usage = _usageReader.GetUsageToday(project);
        EnsureCanSend(project, usage);
    }

    public ValueTask CheckAndAddAsync(long groupId, CancellationToken cancellationToken)
    {
        // Перевірка й лічба — в одній зміні сховища, інакше одночасні надсилання перевищили б ліміт.
        return _store.UpdateAsync(projects => CountSentMessage(projects, groupId), cancellationToken);
    }

    private IReadOnlyList<ProjectSettings> CountSentMessage(IReadOnlyList<ProjectSettings> projects, long groupId)
    {
        ProjectSettings project = GetProject(projects, groupId);
        DailyUsage usage = _usageReader.GetUsageToday(project);
        EnsureCanSend(project, usage);

        DailyUsage changedUsage = usage with { SentCount = usage.SentCount + 1 };
        ProjectSettings changedProject = project with { Usage = changedUsage };
        return projects.ReplaceProject(changedProject);
    }

    private static ProjectSettings GetProject(IReadOnlyList<ProjectSettings> projects, long groupId)
    {
        return projects.FindByGroup(groupId)
            ?? throw new DomainException(ErrorCode.GroupNotAllowed, Texts.GroupNotConnected);
    }

    private static void EnsureCanSend(ProjectSettings project, DailyUsage usage)
    {
        if (project.IsPaused)
        {
            string pauseMessage = Texts.Format(Texts.ProjectPaused, project.RepositoryName);
            throw new DomainException(ErrorCode.Paused, pauseMessage);
        }

        // long: найбільший дозволений ліміт разом із додатком не вміщується в int.
        long allowedCount = (long)project.DailyLimit + usage.ExtraCount;
        if (usage.SentCount >= allowedCount)
        {
            string limitMessage = Texts.Format(Texts.LimitReached, project.RepositoryName, allowedCount);
            throw new DomainException(ErrorCode.LimitReached, limitMessage);
        }
    }
}
