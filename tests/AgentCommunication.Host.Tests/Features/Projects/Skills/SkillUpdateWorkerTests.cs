using AgentCommunication.Domain.Errors;
using AgentCommunication.Host.Features.Projects.Hooks;
using AgentCommunication.Host.Features.Projects.Services;
using AgentCommunication.Host.Features.Projects.Skills;
using AgentCommunication.Host.Features.Projects.Storage;
using AgentCommunication.Host.Tests.Features.Projects.Mocks;
using AgentCommunication.Protocol.Window;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Projects.Skills;

public sealed class SkillUpdateWorkerTests
{
    private const string BrokenFolder = "/work/broken";
    private const string HealthyFolder = "/work/healthy";

    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    private readonly IProjectStore _store = Substitute.For<IProjectStore>();
    private readonly IHookInstaller _installer = Substitute.For<IHookInstaller>();

    [Fact(DisplayName = "Старт Host доставляє скіл у проєкт, підключений до його появи")]
    public async Task Execute_WhenProjectHasNoSkill()
    {
        using ProjectsSandbox sandbox = new();
        string folder = sandbox.CreateRepository("hooked", ProjectsSandbox.RepositoryName);
        string skillPath = Path.Combine(folder, SkillSandbox.SkillFile);
        NewProject project = new() { Folder = folder, GroupId = ProjectsSandbox.GroupId, AreHooksInstalled = true };
        await sandbox.GetService<IProjectEditor>().AddProjectAsync(project, CancellationToken.None);
        File.Delete(skillPath);
        IEnumerable<IHostedService> services = sandbox.GetService<IEnumerable<IHostedService>>();
        SkillUpdateWorker worker = services.OfType<SkillUpdateWorker>().Single();

        await RunAsync(worker);

        Assert.True(File.Exists(skillPath));
    }

    [Fact(DisplayName = "Збій одного репозиторію не зупиняє решти")]
    public async Task Execute_WhenOneProjectFails()
    {
        IOException failure = new();
        SetProjects(BrokenFolder, HealthyFolder);
        _installer.UpdateSkillAsync(BrokenFolder, Arg.Any<CancellationToken>()).Throws(failure);
        using SkillUpdateWorker worker = CreateWorker();

        await RunAsync(worker);

        await _installer.Received(1).UpdateSkillAsync(HealthyFolder, Arg.Any<CancellationToken>());
    }

    [Fact(DisplayName = "Пошкоджений список проєктів не зупиняє процес")]
    public async Task Execute_WhenProjectsAreBroken()
    {
        DomainException failure = new(ErrorCode.Internal, "збій");
        _store.GetProjects().Throws(failure);
        using SkillUpdateWorker worker = CreateWorker();

        Exception? exception = await Record.ExceptionAsync(() => RunAsync(worker));

        Assert.Null(exception);
    }

    [Fact(DisplayName = "Повільний диск не затримує старту")]
    public async Task Start_WhenDiskIsSlow()
    {
        using ManualResetEventSlim disk = new();
        SetProjects(HealthyFolder);
        _installer
            .UpdateSkillAsync(HealthyFolder, Arg.Any<CancellationToken>())
            .Returns(ValueTask.CompletedTask)
            .AndDoes(_ => disk.Wait(Patience));
        using SkillUpdateWorker worker = CreateWorker();

        await worker.StartAsync(CancellationToken.None);
        bool isStillWorking = worker.ExecuteTask?.IsCompleted is false;
        disk.Set();
        await (worker.ExecuteTask ?? Task.CompletedTask);

        Assert.True(isStillWorking);
    }

    private static async Task RunAsync(SkillUpdateWorker worker)
    {
        await worker.StartAsync(CancellationToken.None);
        await (worker.ExecuteTask ?? Task.CompletedTask);
    }

    private SkillUpdateWorker CreateWorker()
    {
        return new(_store, _installer, NullLogger<SkillUpdateWorker>.Instance);
    }

    private void SetProjects(params IReadOnlyList<string> folders)
    {
        IReadOnlyList<ProjectSettings> projects = [.. folders.Select(BuildProject)];
        _store.GetProjects().Returns(projects);
    }

    private static ProjectSettings BuildProject(string folder)
    {
        return new()
        {
            RepositoryName = ProjectsSandbox.RepositoryName,
            Folder = folder,
            GroupId = ProjectsSandbox.GroupId,
            GroupTitle = string.Empty,
            DailyLimit = 1,
            IsPaused = false,
        };
    }
}
