using AgentCommunication.Domain.Connection;
using AgentCommunication.Host.Features.Projects;
using AgentCommunication.Host.Features.Projects.Hooks;
using AgentCommunication.Host.Features.Projects.Skills;
using AgentCommunication.Host.Features.Projects.Storage;
using AgentCommunication.Telegram;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;

namespace AgentCommunication.Host.Tests.Features.Projects.Mocks;

/// <summary>Зріз проєктів зі справжніми файлами й підставним Telegram.</summary>
internal sealed class ProjectsSandbox : IDisposable
{
    public const string RepositoryName = "acme/budget";
    public const long GroupId = 101;
    public const long OtherGroupId = 102;
    public const long BasicGroupId = 103;

    private const string DataFolderName = "data";
    private const string ProgramFolderName = "program files";
    private const string ProgramFileName = "AgentCommunication.Cli.exe";
    private const int MemberCount = 2;

    private static readonly DateTime StartTime = new(2026, 12, 25, 12, 0, 0);

    private readonly TemporaryFolder _folder = new();
    private readonly string _dataFolder;
    private readonly string _programPath;

    private ServiceProvider _services;

    public ProjectsSandbox()
    {
        _dataFolder = _folder.CreateFolder(DataFolderName);
        string programFile = Path.Combine(ProgramFolderName, ProgramFileName);
        _programPath = _folder.WriteFile(programFile, string.Empty);
        Clock = new(StartTime);
        _services = BuildServices();
    }

    public LocalClock Clock { get; }

    public TService GetService<TService>()
        where TService : notnull
    {
        return _services.GetRequiredService<TService>();
    }

    public void ReopenServices()
    {
        _services.Dispose();
        _services = BuildServices();
    }

    public string CreateRepository(string folderName, string repositoryName)
    {
        string config = $"[remote \"origin\"]\n\turl = https://github.com/{repositoryName}.git\n";
        string configPath = Path.Combine(folderName, ".git", "config");
        _folder.WriteFile(configPath, config);
        return Path.Combine(_folder.Path, folderName);
    }

    /// <summary>Тека на місці тимчасового файла: кожен запис списку проєктів завершується збоєм.</summary>
    public void AddSavingObstacle()
    {
        string path = Path.Combine(DataFolderName, "projects.json.tmp");
        _folder.CreateFolder(path);
    }

    public void Dispose()
    {
        _services.Dispose();
        _folder.Dispose();
    }

    private ServiceProvider BuildServices()
    {
        IReadOnlyList<GroupSummary> groups =
        [
            BuildGroup(GroupId, isSupergroup: true),
            BuildGroup(OtherGroupId, isSupergroup: true),
            BuildGroup(BasicGroupId, isSupergroup: false),
        ];
        IGroupDirectory directory = Substitute.For<IGroupDirectory>();
        directory.GetGroupsAsync(Arg.Any<CancellationToken>()).Returns(groups);

        ServiceCollection services = new();
        services.AddLogging();
        services.AddSingleton(Clock.Provider);
        services.AddSingleton(directory);
        services.Configure<ProjectStoreOptions>(options => options.DataFolder = _dataFolder);
        services.Configure<HookOptions>(options => options.ProgramPath = _programPath);
        services.Configure<SkillOptions>(options => options.SourcePath = HookInstallerFactory.BuiltSkillPath);
        services.AddProjects();
        return services.BuildServiceProvider();
    }

    private static GroupSummary BuildGroup(long id, bool isSupergroup)
    {
        return new()
        {
            Id = id,
            Title = $"Група {id}",
            MemberCount = MemberCount,
            IsSupergroup = isSupergroup,
        };
    }
}
