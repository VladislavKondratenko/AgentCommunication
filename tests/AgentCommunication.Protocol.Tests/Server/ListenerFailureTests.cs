using System.IO.Pipes;
using System.Net.Sockets;
using AgentCommunication.Protocol.Channel;
using AgentCommunication.Protocol.Server;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Xunit;

namespace AgentCommunication.Protocol.Tests.Server;

public sealed class ListenerFailureTests : IDisposable
{
    private static readonly TimeSpan _testTimeout = TimeSpan.FromSeconds(20);

    private readonly string _folder = Directory.CreateTempSubdirectory("agentcomm-test-").FullName;
    private readonly CancellationTokenSource _timeout = new(_testTimeout);
    private readonly IListenerFactory _factory = Substitute.For<IListenerFactory>();
    private readonly IConnectionHandler _handler = Substitute.For<IConnectionHandler>();
    private readonly TaskCompletionSource _handling = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly ChannelOptions _options;
    private readonly ListenerFactory _realFactory;
    private readonly ProtocolServer _server;

    public ListenerFailureTests()
    {
        _options = ChannelOptionsBuilder.Build(_folder, hostPath: null);
        _realFactory = new(_options);
        _server = new(_factory, _handler, NullLogger<ProtocolServer>.Instance);
        _handler.RunAsync(Arg.Any<Stream>(), Arg.Any<CancellationToken>()).Returns(call =>
        {
            CancellationToken cancellationToken = call.Arg<CancellationToken>();
            _handling.TrySetResult();
            return WaitForCancellationAsync(cancellationToken);
        });
    }

    [Fact(DisplayName = "Приймання зупинилося — відкриті з'єднання скасовано, і сервер завершується з винятком")]
    public async Task RunAsync_WhenAcceptingStops()
    {
        _factory.CreateListener().Returns(
            _ => _realFactory.CreateListener(),
            _ => _realFactory.CreateListener(),
            _ => throw new UnauthorizedAccessException());

        Task serving = _server.RunAsync(CancellationToken.None).AsTask();
        await using NamedPipeClientStream first = await OpenClientAsync();
        await _handling.Task.WaitAsync(_timeout.Token);
        await using NamedPipeClientStream second = await OpenClientAsync();

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => serving.WaitAsync(_timeout.Token));
    }

    [Fact(DisplayName = "Збій сокета тимчасовий: слухач створюється повторно, з'єднання обслуговано")]
    public async Task RunAsync_WhenSocketFails()
    {
        _factory.CreateListener().Returns(
            _ => _realFactory.CreateListener(),
            _ => throw new SocketException((int)SocketError.TooManyOpenSockets),
            _ => _realFactory.CreateListener());
        using CancellationTokenSource stopping = new();

        Task serving = _server.RunAsync(stopping.Token).AsTask();
        await using NamedPipeClientStream client = await OpenClientAsync();
        Task firstCompleted = await Task.WhenAny(_handling.Task, serving).WaitAsync(_timeout.Token);
        await stopping.CancelAsync();
        await serving;

        Assert.Same(_handling.Task, firstCompleted);
    }

    public void Dispose()
    {
        _timeout.Dispose();
        Directory.Delete(_folder, recursive: true);
    }

    private static async ValueTask WaitForCancellationAsync(CancellationToken cancellationToken)
    {
        Task waiting = Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
        await waiting.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
    }

    private async Task<NamedPipeClientStream> OpenClientAsync()
    {
        NamedPipeClientStream client = new(".", _options.PipeName, PipeDirection.InOut, PipeOptions.Asynchronous);
        await client.ConnectAsync(_timeout.Token);
        return client;
    }
}
