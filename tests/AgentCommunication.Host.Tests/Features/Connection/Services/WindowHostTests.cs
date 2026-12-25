using AgentCommunication.Domain.Connection;
using AgentCommunication.Domain.Projects;
using AgentCommunication.Host.Features.Claims;
using AgentCommunication.Host.Features.Connection.Services;
using AgentCommunication.Host.Features.Delivery.Inbox;
using AgentCommunication.Host.Features.Projects.Repositories;
using AgentCommunication.Host.Features.Projects.Services;
using AgentCommunication.Telegram;
using NSubstitute;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Connection.Services;

public sealed class WindowHostTests
{
    private readonly ITelegramConnection _connection = Substitute.For<ITelegramConnection>();
    private readonly IProjectEditor _editor = Substitute.For<IProjectEditor>();
    private readonly IProjectRegistry _registry = Substitute.For<IProjectRegistry>();
    private readonly IGroupConverter _converter = Substitute.For<IGroupConverter>();
    private readonly WaitingRoom _waitingRoom = new();
    private readonly WindowHost _host;

    public WindowHostTests()
    {
        IGroupDirectory directory = Substitute.For<IGroupDirectory>();
        IRepositoryReader reader = Substitute.For<IRepositoryReader>();
        _host = new(_connection, directory, _converter, reader, _registry, _editor, _waitingRoom);
    }

    [Fact(DisplayName = "Вікно бачить поточний стан з'єднання")]
    public async Task GetConnection_WhenConnected()
    {
        ConnectionStatus expected = new() { State = ConnectionState.Connected };
        _connection.Status.Returns(expected);

        ConnectionStatus status = await _host.GetConnectionAsync(CancellationToken.None);

        Assert.Same(expected, status);
    }

    [Fact(DisplayName = "Вікно отримує проєкти зі станом хуків")]
    public async Task GetProjects_WhenRequested()
    {
        _registry.GetAllWithHooksAsync(Arg.Any<CancellationToken>()).Returns([]);

        IReadOnlyList<ProjectSummary> projects = await _host.GetProjectsAsync(CancellationToken.None);

        Assert.Empty(projects);
        await _registry.DidNotReceive().GetAllAsync(Arg.Any<CancellationToken>());
    }

    [Fact(DisplayName = "Слухачі: рахуються чати цієї групи; чат, що чекає двічі, — один; хто перестав чекати — не слухач")]
    public async Task GetProjects_CountsListeners()
    {
        const long groupId = 1;
        const long otherGroupId = 2;
        const int expected = 2;
        ProjectSummary project = new()
        {
            RepositoryName = "owner/Bookstore", Folder = "Bookstore", GroupId = groupId, GroupTitle = "Bookstore",
            DailyLimit = 50, ExtraToday = 0, SentToday = 0, IsPaused = false,
        };
        _registry.GetAllWithHooksAsync(Arg.Any<CancellationToken>()).Returns([project]);
        AddSeat("first", groupId);
        AddSeat("first", groupId);
        AddSeat("second", groupId);
        AddSeat("third", otherGroupId);
        WaitingSeat finished = AddSeat("fourth", groupId);
        _waitingRoom.Remove(finished);

        IReadOnlyList<ProjectSummary> projects = await _host.GetProjectsAsync(CancellationToken.None);

        ProjectSummary summary = Assert.Single(projects);
        Assert.Equal(expected, summary.ListenerCount);
    }

    [Fact(DisplayName = "Перетворення групи: вікно отримує нову супергрупу")]
    public async Task ConvertGroup_WhenRequested()
    {
        const long basicGroupId = -42;
        using CancellationTokenSource source = new();
        GroupSummary expected = new() { Id = -1000000000077, Title = "Bookstore", MemberCount = 3, IsSupergroup = true };
        _converter.ConvertGroupAsync(basicGroupId, source.Token).Returns(expected);

        GroupSummary supergroup = await _host.ConvertGroupAsync(basicGroupId, source.Token);

        Assert.Same(expected, supergroup);
    }

    [Fact(DisplayName = "Пауза для всіх передається без змін")]
    public async Task UpdatePauseForAll_WhenPaused()
    {
        using CancellationTokenSource source = new();

        await _host.UpdatePauseForAllAsync(isPaused: true, source.Token);

        await _editor.Received(1).UpdatePauseForAllAsync(isPaused: true, source.Token);
    }

    private WaitingSeat AddSeat(string sessionId, long groupId)
    {
        AgentChat chat = new() { SessionId = sessionId, GroupId = groupId };
        WaitingSeat seat = new() { Chat = chat };
        _waitingRoom.Add(seat);
        return seat;
    }
}
