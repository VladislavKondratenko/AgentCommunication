using AgentCommunication.Domain.Connection;
using AgentCommunication.Domain.Projects;
using AgentCommunication.Host.Features.Connection.Services;
using AgentCommunication.Host.Features.Delivery.Agents;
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
    private readonly WindowHost _host;

    public WindowHostTests()
    {
        IGroupDirectory directory = Substitute.For<IGroupDirectory>();
        IRepositoryReader reader = Substitute.For<IRepositoryReader>();
        IChatActivity activity = Substitute.For<IChatActivity>();
        _host = new(_connection, directory, _converter, reader, _registry, _editor, activity);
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
}
