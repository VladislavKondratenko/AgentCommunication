using AgentCommunication.Domain;
using AgentCommunication.Domain.Claims;
using AgentCommunication.Domain.Connection;
using AgentCommunication.Domain.Messages;
using AgentCommunication.Domain.Projects;
using AgentCommunication.Host.Features.Claims;
using AgentCommunication.Host.Features.Delivery;
using AgentCommunication.Host.Features.Delivery.Sync;
using AgentCommunication.Host.Features.Delivery.Wake;
using AgentCommunication.Host.Features.Images;
using AgentCommunication.Host.Features.Projects.Services;
using AgentCommunication.Host.Features.Projects.Storage;
using AgentCommunication.Host.Tests.Features.Delivery.Mocks;
using AgentCommunication.Protocol.Agents;
using AgentCommunication.Protocol.Languages;
using AgentCommunication.Telegram;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NSubstitute;

namespace AgentCommunication.Host.Tests.Features.Claims.Mocks;

/// <summary>Справжні заявки й доставка з тимчасовою текою даних; Telegram і перелік проєктів — дублери (T5).</summary>
internal sealed class HostSandbox : IDisposable
{
    public const string ProjectFolder = "C:/repo";

    private static readonly DateTimeOffset Start = new(2026, 12, 25, 10, 0, 0, TimeSpan.Zero);

    private readonly string _dataFolder = Directory.CreateTempSubdirectory("agentcomm-").FullName;
    private readonly ITelegramConnection _connection = Substitute.For<ITelegramConnection>();
    private readonly IProjectRegistry _projects = Substitute.For<IProjectRegistry>();
    private readonly SandboxTimeProvider _timeProvider = new(Start);

    private ServiceProvider _services;

    public HostSandbox()
    {
        SetProjects(FakeGroup.GroupId);
        Group = new(_timeProvider);
        SetConnected(true);
        _services = BuildServices();
    }

    public FakeGroup Group { get; }
    public FakeSessionMessenger Messenger { get; } = new();
    public LogRecorder Log { get; } = new();
    public TimeProvider Clock => _timeProvider;
    public ITelegramConnection Connection => _connection;
    public string DataFolder => _dataFolder;
    public IAgentHost Agents => GetService<IAgentHost>();

    public TService GetService<TService>()
        where TService : notnull
    {
        return _services.GetRequiredService<TService>();
    }

    public static AgentSession BuildSession(string sessionId)
    {
        return new() { SessionId = sessionId, Folder = ProjectFolder };
    }

    /// <summary>Групи всіх проєктів; проєкт із <see cref="ProjectFolder"/> прив'язано до першої.</summary>
    public void SetProjects(params long[] groupIds)
    {
        IReadOnlyList<ProjectSummary> projects = [.. groupIds.Select(BuildProject)];
        _projects.FindByFolderAsync(ProjectFolder, Arg.Any<CancellationToken>()).Returns(projects.FirstOrDefault());
        _projects.GetAllAsync(Arg.Any<CancellationToken>()).Returns(projects);
    }

    public void SetState(ConnectionState state)
    {
        ConnectionStatus status = new() { State = state };
        _connection.Status.Returns(status);
    }

    public void SetConnected(bool isConnected)
    {
        ConnectionStatus status = new()
        {
            State = isConnected ? ConnectionState.Connected : ConnectionState.Connecting,
            UserId = isConnected ? FakeGroup.OwnerId : null,
        };
        _connection.Status.Returns(status);
    }

    public void AdvanceTime(TimeSpan duration)
    {
        _timeProvider.Advance(duration);
    }

    public void ReopenServices()
    {
        _services.Dispose();
        _services = BuildServices();
    }

    /// <summary>Один прохід фонового циклу, але з очікуванням кожної групи.</summary>
    public async ValueTask ReadMissedAsync(CancellationToken cancellationToken)
    {
        IGroupRoster roster = GetService<IGroupRoster>();
        await roster.UpdateAsync(cancellationToken);
        IReadOnlyList<long> groupIds = await roster.FindBehindGroupsAsync(cancellationToken);
        foreach (long groupId in groupIds)
        {
            await GetService<IGroupSynchronizer>().ReadMissedAsync(groupId, cancellationToken);
        }
    }

    /// <summary>Розрив і відновлення зв'язку з дочитуванням пропущеного.</summary>
    public async ValueTask RestoreConnectionAsync(CancellationToken cancellationToken)
    {
        SetConnected(false);
        await ReadMissedAsync(cancellationToken);
        SetConnected(true);
        await ReadMissedAsync(cancellationToken);
    }

    public ValueTask PublishAsync(GroupMessage message, CancellationToken cancellationToken)
    {
        return PublishAsync(GroupEventKind.Added, message, cancellationToken);
    }

    public ValueTask PublishAsync(GroupEventKind kind, GroupMessage message, CancellationToken cancellationToken)
    {
        GroupEvent groupEvent = new()
        {
            Kind = kind,
            GroupId = message.GroupId,
            MessageId = message.Id,
            Message = kind is GroupEventKind.Deleted ? null : message,
        };
        return GetService<IGroupSynchronizer>().AcceptAsync(groupEvent, cancellationToken);
    }

    public ValueTask<SubmitClaimResult> SubmitAsync(string sessionId, string zone, CancellationToken cancellationToken)
    {
        ClaimDetails details = new() { Summary = "work", Zone = [zone], Branch = "feature/work" };
        SubmitClaimRequest request = new() { Session = BuildSession(sessionId), Details = details };
        return Agents.SubmitClaimAsync(request, cancellationToken);
    }

    public ValueTask<IReadOnlyList<InboxMessage>> ReadAsync(string sessionId, CancellationToken cancellationToken)
    {
        AgentSession session = BuildSession(sessionId);
        return Agents.ReadNewMessagesAsync(session, cancellationToken);
    }

    /// <summary>Заявка іншого розробника, якою її бачать у групі.</summary>
    public GroupMessage AddColleagueClaim(string zone)
    {
        string text = $"{AgentMark.Value} Беру: робота колеги\nЗона: {zone}\nГілка: feature/colleague";
        return Group.AddMessage(FakeGroup.ColleagueId, text);
    }

    public void Dispose()
    {
        _services.Dispose();
        Directory.Delete(_dataFolder, recursive: true);
    }

    /// <summary>Робить неможливим запис файлу стану: місце тимчасового файла займає тека.</summary>
    public string CreateWriteObstacle(string fileName)
    {
        string path = Path.Combine(_dataFolder, $"{fileName}.tmp");
        Directory.CreateDirectory(path);
        return path;
    }

    private static ProjectSummary BuildProject(long groupId)
    {
        return new()
        {
            RepositoryName = $"team/repo{groupId}",
            Folder = ProjectFolder,
            GroupId = groupId,
            GroupTitle = "Team",
            DailyLimit = 50,
            ExtraToday = 0,
            SentToday = 0,
            IsPaused = false,
        };
    }

    private ServiceProvider BuildServices()
    {
        ServiceCollection services = new();
        services.AddLogging(builder => builder.AddProvider(Log));
        services.Configure<ProjectStoreOptions>(options => options.DataFolder = _dataFolder);
        services.AddSingleton<TimeProvider>(_timeProvider);
        services.AddSingleton(_connection);
        services.AddSingleton(_projects);
        services.AddSingleton<IGroupMessenger>(Group);
        services.AddSingleton(Substitute.For<IGroupFeed>());
        services.AddSingleton<ILanguagePreference>(new UkrainianPreference());
        services.AddSingleton<ILocalCipher>(new FakeCipher());

        services.AddDomain().AddClaims().AddImages().AddDelivery();
        services.AddSingleton<ISessionMessenger>(Messenger);
        return services.BuildServiceProvider(validateScopes: true);
    }
}
