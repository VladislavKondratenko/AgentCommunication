using AgentCommunication.Domain.Errors;
using AgentCommunication.Domain.Projects;
using AgentCommunication.Host.Features.Projects.Services;
using AgentCommunication.Host.Tests.Features.Projects.Mocks;
using AgentCommunication.Protocol.Window;
using AgentCommunication.Telegram;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Projects.Services;

public sealed class ProjectEditorTests : IDisposable
{
    private const string OtherRepositoryName = "acme/coach";
    private const int DefaultLimit = 50;

    private readonly ProjectsSandbox _sandbox = new();

    private IProjectEditor Editor => _sandbox.GetService<IProjectEditor>();

    private IGroupWhitelist Whitelist => _sandbox.GetService<IGroupWhitelist>();

    [Fact(DisplayName = "Новий проєкт має типовий ліміт, його група потрапляє в білий список")]
    public async Task AddProject_WhenGroupIsSupergroup()
    {
        bool isAllowedBefore = Whitelist.IsAllowed(ProjectsSandbox.GroupId);

        await AddProjectAsync(ProjectsSandbox.RepositoryName, ProjectsSandbox.GroupId);

        IReadOnlyList<ProjectSummary> projects = await GetProjectsAsync();
        ProjectSummary project = Assert.Single(projects);
        Assert.False(isAllowedBefore);
        Assert.True(Whitelist.IsAllowed(ProjectsSandbox.GroupId));
        Assert.False(Whitelist.IsAllowed(ProjectsSandbox.OtherGroupId));
        Assert.Equal(ProjectsSandbox.RepositoryName, project.RepositoryName);
        Assert.Equal(DefaultLimit, project.DailyLimit);
        Assert.False(project.IsPaused);
    }

    [Fact(DisplayName = "Звичайна група не підходить")]
    public async Task AddProject_WhenGroupIsBasic()
    {
        DomainException exception = await Assert.ThrowsAsync<DomainException>(
            () => AddProjectAsync(ProjectsSandbox.RepositoryName, ProjectsSandbox.BasicGroupId));

        IReadOnlyList<ProjectSummary> projects = await GetProjectsAsync();
        Assert.Equal(ErrorCode.GroupNotSupergroup, exception.Code);
        Assert.Empty(projects);
    }

    [Fact(DisplayName = "Групи, якої немає в людини, додати не можна")]
    public async Task AddProject_WhenGroupIsUnknown()
    {
        const long unknownGroupId = 999;

        DomainException exception = await Assert.ThrowsAsync<DomainException>(
            () => AddProjectAsync(ProjectsSandbox.RepositoryName, unknownGroupId));

        Assert.Equal(ErrorCode.InvalidInput, exception.Code);
    }

    [Fact(DisplayName = "Одна група — один проєкт")]
    public async Task AddProject_WhenGroupIsTaken()
    {
        await AddProjectAsync(ProjectsSandbox.RepositoryName, ProjectsSandbox.GroupId);

        DomainException exception = await Assert.ThrowsAsync<DomainException>(
            () => AddProjectAsync(OtherRepositoryName, ProjectsSandbox.GroupId));

        IReadOnlyList<ProjectSummary> projects = await GetProjectsAsync();
        Assert.Equal(ErrorCode.InvalidInput, exception.Code);
        Assert.Single(projects);
    }

    [Fact(DisplayName = "Той самий репозиторій двічі не додається, навіть з іншим регістром назви")]
    public async Task AddProject_WhenRepositoryIsAdded()
    {
        string sameName = ProjectsSandbox.RepositoryName.ToUpperInvariant();
        await AddProjectAsync(ProjectsSandbox.RepositoryName, ProjectsSandbox.GroupId);

        DomainException exception = await Assert.ThrowsAsync<DomainException>(
            () => AddProjectAsync(sameName, ProjectsSandbox.OtherGroupId));

        Assert.Equal(ErrorCode.InvalidInput, exception.Code);
    }

    [Fact(DisplayName = "Зміна групи на зайняту відхиляється, на вільну — переносить білий список")]
    public async Task UpdateProject_WhenGroupChanges()
    {
        const long freeGroupId = ProjectsSandbox.OtherGroupId;
        ProjectChange change = new() { RepositoryName = ProjectsSandbox.RepositoryName, GroupId = freeGroupId };
        await AddProjectAsync(ProjectsSandbox.RepositoryName, ProjectsSandbox.GroupId);
        await AddProjectAsync(OtherRepositoryName, freeGroupId);

        DomainException exception = await Assert.ThrowsAsync<DomainException>(() => UpdateProjectAsync(change));
        await Editor.RemoveProjectAsync(OtherRepositoryName, CancellationToken.None);
        await UpdateProjectAsync(change);

        Assert.Equal(ErrorCode.InvalidInput, exception.Code);
        Assert.True(Whitelist.IsAllowed(freeGroupId));
        Assert.False(Whitelist.IsAllowed(ProjectsSandbox.GroupId));
    }

    [Fact(DisplayName = "Зміна одного параметра не чіпає інших")]
    public async Task UpdateProject_WhenOnlyPauseChanges()
    {
        ProjectChange change = new() { RepositoryName = ProjectsSandbox.RepositoryName, IsPaused = true };
        await AddProjectAsync(ProjectsSandbox.RepositoryName, ProjectsSandbox.GroupId);

        await UpdateProjectAsync(change);

        IReadOnlyList<ProjectSummary> projects = await GetProjectsAsync();
        ProjectSummary project = Assert.Single(projects);
        Assert.True(project.IsPaused);
        Assert.Equal(DefaultLimit, project.DailyLimit);
        Assert.Equal(ProjectsSandbox.GroupId, project.GroupId);
    }

    [Fact(DisplayName = "Зміна непідключеного проєкту — помилка")]
    public async Task UpdateProject_WhenProjectIsUnknown()
    {
        ProjectChange change = new() { RepositoryName = OtherRepositoryName, IsPaused = true };

        DomainException exception = await Assert.ThrowsAsync<DomainException>(() => UpdateProjectAsync(change));

        Assert.Equal(ErrorCode.ProjectNotFound, exception.Code);
    }

    [Fact(DisplayName = "Прибраний проєкт зникає з білого списку й після перезапуску")]
    public async Task RemoveProject_WhenRestarted()
    {
        await AddProjectAsync(ProjectsSandbox.RepositoryName, ProjectsSandbox.GroupId);

        await Editor.RemoveProjectAsync(ProjectsSandbox.RepositoryName, CancellationToken.None);
        _sandbox.ReopenServices();

        IReadOnlyList<ProjectSummary> projects = await GetProjectsAsync();
        Assert.False(Whitelist.IsAllowed(ProjectsSandbox.GroupId));
        Assert.Empty(projects);
    }

    [Fact(DisplayName = "Інший клон того самого репозиторію належить проєкту, чужа тека — ні")]
    public async Task FindByFolder_WhenOtherCloneExists()
    {
        IProjectRegistry registry = _sandbox.GetService<IProjectRegistry>();
        string otherClone = _sandbox.CreateRepository("budget-copy", ProjectsSandbox.RepositoryName);
        string otherRepository = _sandbox.CreateRepository("coach-only", OtherRepositoryName);
        await AddProjectAsync(ProjectsSandbox.RepositoryName, ProjectsSandbox.GroupId);

        ProjectSummary? found = await registry.FindByFolderAsync(otherClone, CancellationToken.None);
        ProjectSummary? missing = await registry.FindByFolderAsync(otherRepository, CancellationToken.None);

        Assert.Equal(ProjectsSandbox.GroupId, found?.GroupId);
        Assert.Null(missing);
    }

    public void Dispose()
    {
        _sandbox.Dispose();
    }

    private async Task AddProjectAsync(string repositoryName, long groupId)
    {
        string folder = _sandbox.CreateRepository(repositoryName, repositoryName);
        NewProject project = new() { Folder = folder, GroupId = groupId };
        await Editor.AddProjectAsync(project, CancellationToken.None);
    }

    private async Task UpdateProjectAsync(ProjectChange change)
    {
        await Editor.UpdateProjectAsync(change, CancellationToken.None);
    }

    private async Task<IReadOnlyList<ProjectSummary>> GetProjectsAsync()
    {
        IProjectRegistry registry = _sandbox.GetService<IProjectRegistry>();
        return await registry.GetAllAsync(CancellationToken.None);
    }
}
