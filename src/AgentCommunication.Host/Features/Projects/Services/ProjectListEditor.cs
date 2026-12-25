using AgentCommunication.Domain.Connection;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Host.Features.Projects.Quota;
using AgentCommunication.Host.Features.Projects.Storage;
using AgentCommunication.Host.Resources;
using AgentCommunication.Protocol.Window;

namespace AgentCommunication.Host.Features.Projects.Services;

internal sealed class ProjectListEditor : IProjectListEditor
{
    // X22: розмір кнопки «Додати 10».
    private const int ExtraStep = 10;

    private readonly IDailyUsageReader _usageReader;

    public ProjectListEditor(IDailyUsageReader usageReader)
    {
        _usageReader = usageReader;
    }

    public IReadOnlyList<ProjectSettings> AppendProject(IReadOnlyList<ProjectSettings> projects, ProjectSettings settings)
    {
        if (projects.FindByRepository(settings.RepositoryName) is not null)
        {
            string message = Texts.Format(Texts.ProjectAlreadyAdded, settings.RepositoryName);
            throw new DomainException(ErrorCode.InvalidInput, message);
        }

        EnsureGroupIsFree(projects, settings);
        return [.. projects, settings];
    }

    public IReadOnlyList<ProjectSettings> ApplyChange(
        IReadOnlyList<ProjectSettings> projects, ProjectChange change, GroupSummary? group)
    {
        ProjectSettings project = GetProject(projects, change.RepositoryName);
        ProjectSettings changed = project with
        {
            DailyLimit = change.DailyLimit ?? project.DailyLimit,
            IsPaused = change.IsPaused ?? project.IsPaused,
            GroupId = group?.Id ?? project.GroupId,
            GroupTitle = group?.Title ?? project.GroupTitle,
        };

        EnsureGroupIsFree(projects, changed);
        return projects.ReplaceProject(changed);
    }

    public IReadOnlyList<ProjectSettings> ExpandLimitToday(IReadOnlyList<ProjectSettings> projects, string repositoryName)
    {
        ProjectSettings project = GetProject(projects, repositoryName);
        DailyUsage usage = _usageReader.GetUsageToday(project);
        DailyUsage changedUsage = usage with { ExtraCount = usage.ExtraCount + ExtraStep };
        ProjectSettings changedProject = project with { Usage = changedUsage };
        return projects.ReplaceProject(changedProject);
    }

    public IReadOnlyList<ProjectSettings> DropProject(IReadOnlyList<ProjectSettings> projects, string repositoryName)
    {
        ProjectSettings project = GetProject(projects, repositoryName);
        return [.. projects.Where(x => x != project)];
    }

    public ProjectSettings GetProject(IReadOnlyList<ProjectSettings> projects, string repositoryName)
    {
        string message = Texts.Format(Texts.ProjectNotConnected, repositoryName);
        return projects.FindByRepository(repositoryName) ?? throw new DomainException(ErrorCode.ProjectNotFound, message);
    }

    // X12: у проєктів різні розробники, тож спільна група показала б чужу роботу.
    private static void EnsureGroupIsFree(IReadOnlyList<ProjectSettings> projects, ProjectSettings settings)
    {
        ProjectSettings? owner = projects.FindByGroup(settings.GroupId);
        if (owner is not null && owner.RepositoryName != settings.RepositoryName)
        {
            string message = Texts.Format(Texts.GroupAlreadyUsed, owner.RepositoryName);
            throw new DomainException(ErrorCode.InvalidInput, message);
        }
    }
}
