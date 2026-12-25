using AgentCommunication.Domain.Connection;
using AgentCommunication.Domain.Projects;
using AgentCommunication.Host.Features.Connection.Services;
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
    private readonly WindowHost _host;

    public WindowHostTests()
    {
        IGroupDirectory directory = Substitute.For<IGroupDirectory>();
        IRepositoryReader reader = Substitute.For<IRepositoryReader>();
        _host = new(_connection, directory, reader, _registry, _editor);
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
        IReadOnlyList<ProjectSummary> expected = [];
        _registry.GetAllWithHooksAsync(Arg.Any<CancellationToken>()).Returns(expected);

        IReadOnlyList<ProjectSummary> projects = await _host.GetProjectsAsync(CancellationToken.None);

        Assert.Same(expected, projects);
        await _registry.DidNotReceive().GetAllAsync(Arg.Any<CancellationToken>());
    }

    [Fact(DisplayName = "Пауза для всіх передається без змін")]
    public async Task UpdatePauseForAll_WhenPaused()
    {
        using CancellationTokenSource source = new();

        await _host.UpdatePauseForAllAsync(isPaused: true, source.Token);

        await _editor.Received(1).UpdatePauseForAllAsync(isPaused: true, source.Token);
    }
}
