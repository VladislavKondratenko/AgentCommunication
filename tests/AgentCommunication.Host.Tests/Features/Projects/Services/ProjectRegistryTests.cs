using AgentCommunication.Domain.Projects;
using AgentCommunication.Host.Features.Projects.Hooks;
using AgentCommunication.Host.Features.Projects.Quota;
using AgentCommunication.Host.Features.Projects.Repositories;
using AgentCommunication.Host.Features.Projects.Services;
using AgentCommunication.Host.Features.Projects.Storage;
using AgentCommunication.Host.Tests.Features.Projects.Mocks;
using AgentCommunication.Protocol.Window;
using NSubstitute;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Projects.Services;

public sealed class ProjectRegistryTests : IDisposable
{
    private readonly ProjectsSandbox _sandbox = new();

    [Fact(DisplayName = "Команда агента й доставка не читають файлів хуків, вікно — читає")]
    public async Task Find_WhenHooksAreNotNeeded()
    {
        IHookInstaller installer = Substitute.For<IHookInstaller>();
        installer.HasHooksAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(true);
        ProjectRegistry registry = CreateRegistry(installer);
        string folder = await AddProjectAsync();

        ProjectSummary? found = await registry.FindByFolderAsync(folder, CancellationToken.None);
        await registry.GetAllAsync(CancellationToken.None);
        int callsBefore = installer.ReceivedCalls().Count();
        IReadOnlyList<ProjectSummary> projects = await registry.GetAllWithHooksAsync(CancellationToken.None);

        ProjectSummary project = Assert.Single(projects);
        Assert.NotNull(found);
        Assert.Equal(0, callsBefore);
        Assert.True(project.AreHooksInstalled);
    }

    [Fact(DisplayName = "Зміну групи й прибирання проєкту видно в переліку одразу")]
    public async Task GetAll_WhenProjectChanges()
    {
        IProjectRegistry registry = _sandbox.GetService<IProjectRegistry>();
        IProjectEditor editor = _sandbox.GetService<IProjectEditor>();
        ProjectChange change = new()
        {
            RepositoryName = ProjectsSandbox.RepositoryName,
            GroupId = ProjectsSandbox.OtherGroupId,
        };
        await AddProjectAsync();

        await editor.UpdateProjectAsync(change, CancellationToken.None);
        IReadOnlyList<ProjectSummary> changed = await registry.GetAllAsync(CancellationToken.None);
        await editor.RemoveProjectAsync(ProjectsSandbox.RepositoryName, CancellationToken.None);
        IReadOnlyList<ProjectSummary> remaining = await registry.GetAllAsync(CancellationToken.None);

        ProjectSummary project = Assert.Single(changed);
        Assert.Equal(ProjectsSandbox.OtherGroupId, project.GroupId);
        Assert.Empty(remaining);
    }

    public void Dispose()
    {
        _sandbox.Dispose();
    }

    private ProjectRegistry CreateRegistry(IHookInstaller installer)
    {
        IProjectStore store = _sandbox.GetService<IProjectStore>();
        IRepositoryReader repositoryReader = _sandbox.GetService<IRepositoryReader>();
        IDailyUsageReader usageReader = _sandbox.GetService<IDailyUsageReader>();
        return new(store, repositoryReader, usageReader, installer);
    }

    private async Task<string> AddProjectAsync()
    {
        string folder = _sandbox.CreateRepository("budget", ProjectsSandbox.RepositoryName);
        NewProject project = new() { Folder = folder, GroupId = ProjectsSandbox.GroupId };
        IProjectEditor editor = _sandbox.GetService<IProjectEditor>();
        await editor.AddProjectAsync(project, CancellationToken.None);
        return folder;
    }
}
