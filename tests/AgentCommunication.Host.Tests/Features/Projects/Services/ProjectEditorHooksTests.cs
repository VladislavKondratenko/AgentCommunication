using AgentCommunication.Domain.Errors;
using AgentCommunication.Domain.Projects;
using AgentCommunication.Host.Features.Projects.Services;
using AgentCommunication.Host.Tests.Features.Projects.Mocks;
using AgentCommunication.Protocol.Window;
using AgentCommunication.Telegram;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Projects.Services;

public sealed class ProjectEditorHooksTests : IDisposable
{
    private const string SettingsFile = ".claude/settings.local.json";

    private readonly ProjectsSandbox _sandbox = new();

    private IProjectEditor Editor => _sandbox.GetService<IProjectEditor>();

    private IGroupWhitelist Whitelist => _sandbox.GetService<IGroupWhitelist>();

    [Fact(DisplayName = "Хуки ставляться разом із проєктом, вимикаються окремо й прибираються з ним")]
    public async Task AddProject_WhenHooksRequested()
    {
        ProjectChange disabling = new() { RepositoryName = ProjectsSandbox.RepositoryName, AreHooksInstalled = false };
        ProjectChange enabling = new() { RepositoryName = ProjectsSandbox.RepositoryName, AreHooksInstalled = true };
        NewProject project = BuildProjectWithHooks();

        await Editor.AddProjectAsync(project, CancellationToken.None);
        bool areInstalledAfterAdding = await HasHooksAsync();
        await UpdateProjectAsync(disabling);
        bool areInstalledAfterDisabling = await HasHooksAsync();
        await UpdateProjectAsync(enabling);
        await Editor.RemoveProjectAsync(ProjectsSandbox.RepositoryName, CancellationToken.None);

        string settingsPath = Path.Combine(project.Folder, SettingsFile);
        string settings = await File.ReadAllTextAsync(settingsPath);
        string skillPath = Path.Combine(project.Folder, SkillSandbox.SkillFile);
        Assert.True(areInstalledAfterAdding);
        Assert.False(areInstalledAfterDisabling);
        Assert.DoesNotContain("hook", settings, StringComparison.Ordinal);
        Assert.False(File.Exists(skillPath));
    }

    [Fact(DisplayName = "Хуки не стали — проєкт не лишається доданим")]
    public async Task AddProject_WhenHooksRefused()
    {
        NewProject project = BuildProjectWithHooks();
        string settingsPath = Path.Combine(project.Folder, SettingsFile);
        Directory.CreateDirectory(Path.Combine(project.Folder, ".claude"));
        await File.WriteAllTextAsync(settingsPath, "{ broken");

        DomainException exception = await Assert.ThrowsAsync<DomainException>(
            async () => await Editor.AddProjectAsync(project, CancellationToken.None));

        IReadOnlyList<ProjectSummary> projects = await GetProjectsAsync();
        Assert.Equal(ErrorCode.InvalidInput, exception.Code);
        Assert.Empty(projects);
        Assert.False(Whitelist.IsAllowed(ProjectsSandbox.GroupId));
    }

    [Fact(DisplayName = "Хуки відмовили — ліміт і група з того самого запиту теж не збережені")]
    public async Task UpdateProject_WhenHooksRefused()
    {
        const int newLimit = 7;
        ProjectChange change = new()
        {
            RepositoryName = ProjectsSandbox.RepositoryName,
            DailyLimit = newLimit,
            GroupId = ProjectsSandbox.OtherGroupId,
            AreHooksInstalled = true,
        };
        NewProject project = BuildProjectWithHooks() with { AreHooksInstalled = false };
        await Editor.AddProjectAsync(project, CancellationToken.None);
        Directory.CreateDirectory(Path.Combine(project.Folder, ".claude"));
        await File.WriteAllTextAsync(Path.Combine(project.Folder, SettingsFile), "{ broken");

        await Assert.ThrowsAsync<DomainException>(() => UpdateProjectAsync(change));

        IReadOnlyList<ProjectSummary> projects = await GetProjectsAsync();
        ProjectSummary actual = Assert.Single(projects);
        Assert.NotEqual(newLimit, actual.DailyLimit);
        Assert.Equal(ProjectsSandbox.GroupId, actual.GroupId);
    }

    [Theory(DisplayName = "Збереження не вдалося — хуки повертаються до попереднього стану")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task UpdateProject_WhenSavingFails(bool wereInstalled)
    {
        bool shouldInstall = wereInstalled is false;
        ProjectChange change = new() { RepositoryName = ProjectsSandbox.RepositoryName, AreHooksInstalled = shouldInstall };
        NewProject project = BuildProjectWithHooks() with { AreHooksInstalled = wereInstalled };
        await Editor.AddProjectAsync(project, CancellationToken.None);
        _sandbox.AddSavingObstacle();

        await Assert.ThrowsAnyAsync<Exception>(() => UpdateProjectAsync(change));

        bool areInstalled = await HasHooksAsync();
        bool hasSkill = File.Exists(Path.Combine(project.Folder, SkillSandbox.SkillFile));
        Assert.Equal(wereInstalled, areInstalled);
        Assert.Equal(wereInstalled, hasSkill);
    }

    [Fact(DisplayName = "Хуки стояли поруч із чужим скілом — невдале вимкнення однаково їх повертає")]
    public async Task UpdateProject_WhenSavingFailsAndSkillIsForeign()
    {
        const string foreignSkill = "team rules";
        ProjectChange change = new() { RepositoryName = ProjectsSandbox.RepositoryName, AreHooksInstalled = false };
        NewProject project = BuildProjectWithHooks();
        await Editor.AddProjectAsync(project, CancellationToken.None);
        string skillPath = Path.Combine(project.Folder, SkillSandbox.SkillFile);
        await File.WriteAllTextAsync(skillPath, foreignSkill);
        _sandbox.AddSavingObstacle();

        await Assert.ThrowsAnyAsync<Exception>(() => UpdateProjectAsync(change));

        bool areInstalled = await HasHooksAsync();
        string skill = await File.ReadAllTextAsync(skillPath);
        Assert.True(areInstalled);
        Assert.Equal(foreignSkill, skill);
    }

    [Fact(DisplayName = "Зайнята група відхиляється до того, як змінено файли репозиторію")]
    public async Task AddProject_WhenGroupIsTaken()
    {
        string otherFolder = _sandbox.CreateRepository("other", "acme/other");
        NewProject other = new() { Folder = otherFolder, GroupId = ProjectsSandbox.GroupId };
        NewProject project = BuildProjectWithHooks();
        await Editor.AddProjectAsync(other, CancellationToken.None);

        await Assert.ThrowsAsync<DomainException>(
            async () => await Editor.AddProjectAsync(project, CancellationToken.None));

        string settingsPath = Path.Combine(project.Folder, SettingsFile);
        Assert.False(File.Exists(settingsPath));
    }

    public void Dispose()
    {
        _sandbox.Dispose();
    }

    private NewProject BuildProjectWithHooks()
    {
        string folder = _sandbox.CreateRepository("hooked", ProjectsSandbox.RepositoryName);
        return new() { Folder = folder, GroupId = ProjectsSandbox.GroupId, AreHooksInstalled = true };
    }

    private async Task<bool> HasHooksAsync()
    {
        IReadOnlyList<ProjectSummary> projects = await GetProjectsAsync();
        return projects.Single().AreHooksInstalled;
    }

    private async Task UpdateProjectAsync(ProjectChange change)
    {
        await Editor.UpdateProjectAsync(change, CancellationToken.None);
    }

    private async Task<IReadOnlyList<ProjectSummary>> GetProjectsAsync()
    {
        IProjectRegistry registry = _sandbox.GetService<IProjectRegistry>();
        return await registry.GetAllWithHooksAsync(CancellationToken.None);
    }
}
