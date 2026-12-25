using AgentCommunication.Domain.Connection;
using AgentCommunication.Domain.Projects;
using AgentCommunication.Host.Features.Projects.Hooks;
using AgentCommunication.Host.Features.Projects.Repositories;
using AgentCommunication.Host.Features.Projects.Storage;
using AgentCommunication.Host.Features.Projects.Validators;
using AgentCommunication.Protocol.Window;

namespace AgentCommunication.Host.Features.Projects.Services;

internal sealed class ProjectEditor : IProjectEditor
{
    // X22: типовий ліміт.
    private const int DefaultDailyLimit = 50;

    private readonly IProjectStore _store;
    private readonly IRepositoryReader _repositoryReader;
    private readonly ISupergroupReader _supergroupReader;
    private readonly IProjectListEditor _listEditor;
    private readonly IProjectChangeValidator _changeValidator;
    private readonly IHookSwitcher _hookSwitcher;

    public ProjectEditor(
        IProjectStore store,
        IRepositoryReader repositoryReader,
        ISupergroupReader supergroupReader,
        IProjectListEditor listEditor,
        IProjectChangeValidator changeValidator,
        IHookSwitcher hookSwitcher)
    {
        _store = store;
        _repositoryReader = repositoryReader;
        _supergroupReader = supergroupReader;
        _listEditor = listEditor;
        _changeValidator = changeValidator;
        _hookSwitcher = hookSwitcher;
    }

    public async ValueTask AddProjectAsync(NewProject project, CancellationToken cancellationToken)
    {
        RepositoryInfo repository = await _repositoryReader.GetRepositoryAsync(project.Folder, cancellationToken);
        GroupSummary group = await _supergroupReader.GetSupergroupAsync(project.GroupId, cancellationToken);
        ProjectSettings settings = new()
        {
            RepositoryName = repository.Name,
            Folder = repository.Folder,
            GroupId = group.Id,
            GroupTitle = group.Title,
            DailyLimit = DefaultDailyLimit,
            IsPaused = false,
        };

        if (project.AreHooksInstalled is false)
        {
            await _store.UpdateAsync(AppendProject, cancellationToken);
            return;
        }

        HookChange hooks = new() { Folder = settings.Folder, ShouldInstall = true };
        await SaveWithHooksAsync(hooks, AppendProject, cancellationToken);

        IReadOnlyList<ProjectSettings> AppendProject(IReadOnlyList<ProjectSettings> projects) =>
            _listEditor.AppendProject(projects, settings);
    }

    public async ValueTask UpdateProjectAsync(ProjectChange change, CancellationToken cancellationToken)
    {
        _changeValidator.Validate(change);
        GroupSummary? group = change.GroupId is long groupId
            ? await _supergroupReader.GetSupergroupAsync(groupId, cancellationToken)
            : null;

        if (change.AreHooksInstalled is not bool shouldInstall)
        {
            await _store.UpdateAsync(ApplyChange, cancellationToken);
            return;
        }

        HookChange hooks = new() { Folder = GetFolder(change.RepositoryName), ShouldInstall = shouldInstall };
        await SaveWithHooksAsync(hooks, ApplyChange, cancellationToken);

        IReadOnlyList<ProjectSettings> ApplyChange(IReadOnlyList<ProjectSettings> projects) =>
            _listEditor.ApplyChange(projects, change, group);
    }

    public ValueTask AddExtraForTodayAsync(string repositoryName, CancellationToken cancellationToken)
    {
        return _store.UpdateAsync(projects => _listEditor.ExpandLimitToday(projects, repositoryName), cancellationToken);
    }

    public ValueTask RemoveProjectAsync(string repositoryName, CancellationToken cancellationToken)
    {
        HookChange hooks = new() { Folder = GetFolder(repositoryName), ShouldInstall = false };
        return SaveWithHooksAsync(hooks, projects => _listEditor.DropProject(projects, repositoryName), cancellationToken);
    }

    public ValueTask UpdatePauseForAllAsync(bool isPaused, CancellationToken cancellationToken)
    {
        return _store.UpdateAsync(projects => [.. projects.Select(x => x with { IsPaused = isPaused })], cancellationToken);
    }

    private async ValueTask SaveWithHooksAsync(
        HookChange hooks,
        Func<IReadOnlyList<ProjectSettings>, IReadOnlyList<ProjectSettings>> change,
        CancellationToken cancellationToken)
    {
        // Чиста перевірка наперед: зміна, яку відхилять правила, не повинна торкатися файлів репозиторію.
        IReadOnlyList<ProjectSettings> projects = _store.GetProjects();
        change(projects);

        await _hookSwitcher.ApplyAsync(hooks, token => _store.UpdateAsync(change, token), cancellationToken);
    }

    private string GetFolder(string repositoryName)
    {
        IReadOnlyList<ProjectSettings> projects = _store.GetProjects();
        return _listEditor.GetProject(projects, repositoryName).Folder;
    }
}
