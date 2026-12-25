using AgentCommunication.Domain.Projects;
using AgentCommunication.Host.Features.Projects.Hooks;
using AgentCommunication.Host.Features.Projects.Quota;
using AgentCommunication.Host.Features.Projects.Repositories;
using AgentCommunication.Host.Features.Projects.Storage;

namespace AgentCommunication.Host.Features.Projects.Services;

internal sealed class ProjectRegistry : IProjectRegistry
{
    private readonly IProjectStore _store;
    private readonly IRepositoryReader _repositoryReader;
    private readonly IDailyUsageReader _usageReader;
    private readonly IHookInstaller _hookInstaller;

    public ProjectRegistry(
        IProjectStore store,
        IRepositoryReader repositoryReader,
        IDailyUsageReader usageReader,
        IHookInstaller hookInstaller)
    {
        _store = store;
        _repositoryReader = repositoryReader;
        _usageReader = usageReader;
        _hookInstaller = hookInstaller;
    }

    public async ValueTask<ProjectSummary?> FindByFolderAsync(string folder, CancellationToken cancellationToken)
    {
        RepositoryInfo? repository = await _repositoryReader.FindRepositoryAsync(folder, cancellationToken);
        if (repository is null)
        {
            return null;
        }

        ProjectSettings? project = _store.GetProjects().FindByRepository(repository.Name);
        return project is null ? null : BuildSummary(project);
    }

    public ValueTask<IReadOnlyList<ProjectSummary>> GetAllAsync(CancellationToken cancellationToken)
    {
        IEnumerable<ProjectSettings> projects =
            _store.GetProjects().OrderBy(x => x.RepositoryName, StringComparer.OrdinalIgnoreCase);
        IReadOnlyList<ProjectSummary> summaries = [.. projects.Select(BuildSummary)];
        return ValueTask.FromResult(summaries);
    }

    public async ValueTask<IReadOnlyList<ProjectSummary>> GetAllWithHooksAsync(CancellationToken cancellationToken)
    {
        List<ProjectSummary> summaries = [];
        foreach (ProjectSummary project in await GetAllAsync(cancellationToken))
        {
            bool areHooksInstalled = await _hookInstaller.HasHooksAsync(project.Folder, cancellationToken);
            ProjectSummary summary = project with { AreHooksInstalled = areHooksInstalled };
            summaries.Add(summary);
        }

        return summaries;
    }

    private ProjectSummary BuildSummary(ProjectSettings project)
    {
        DailyUsage usageToday = _usageReader.GetUsageToday(project);
        return project.MapToSummary(usageToday);
    }
}
