using AgentCommunication.Host.Features.Connection.Startup;
using AgentCommunication.Protocol.Server;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NSubstitute;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Connection.Startup;

public sealed class HostRunnerTests
{
    private readonly IProtocolServer _server = Substitute.For<IProtocolServer>();
    private readonly IHostedService _service = Substitute.For<IHostedService>();
    private readonly IHostLock _hostLock = Substitute.For<IHostLock>();
    private readonly IDisposable _ownership = Substitute.For<IDisposable>();
    private readonly IAsyncDisposable _connection = Substitute.For<IAsyncDisposable>();

    [Fact(DisplayName = "Другий екземпляр завершується, не запустивши жодної служби")]
    public async Task Run_WhenOtherHostIsRunning()
    {
        _hostLock.TryAcquire().Returns((IDisposable?)null);
        using IHost host = BuildHost();

        await HostRunner.RunAsync(host);

        _ = _server.DidNotReceive().RunAsync(Arg.Any<CancellationToken>());
        await _service.DidNotReceive().StartAsync(Arg.Any<CancellationToken>());
    }

    [Fact(DisplayName = "Канал стартує раніше за служби, його зупинка завершує процес, а замок переживає з'єднання")]
    public async Task Run_WhenServerStops()
    {
        _hostLock.TryAcquire().Returns(_ownership);
        TaskCompletionSource serving = new();
        ValueTask servingTask = new(serving.Task);
        _server.RunAsync(Arg.Any<CancellationToken>()).Returns(servingTask);
        _service.StartAsync(Arg.Any<CancellationToken>()).Returns(Task.CompletedTask);
        _service.StopAsync(Arg.Any<CancellationToken>()).Returns(Task.CompletedTask);
        using IHost host = BuildHost();
        IHostApplicationLifetime lifetime = host.Services.GetRequiredService<IHostApplicationLifetime>();
        host.Services.GetRequiredService<IAsyncDisposable>();
        lifetime.ApplicationStarted.Register(serving.SetResult);

        await HostRunner.RunAsync(host);

        Received.InOrder(() =>
        {
            _ = _hostLock.TryAcquire();
            _ = _server.RunAsync(Arg.Any<CancellationToken>());
            _ = _service.StartAsync(Arg.Any<CancellationToken>());
            _ = _service.StopAsync(Arg.Any<CancellationToken>());
            _ = _connection.DisposeAsync();
            _ownership.Dispose();
        });
    }

    private IHost BuildHost()
    {
        HostApplicationBuilderSettings settings = new() { DisableDefaults = true };
        HostApplicationBuilder builder = new(settings);
        builder.Services.AddSingleton(_server);
        builder.Services.AddSingleton(_service);
        builder.Services.AddSingleton(_hostLock);
        // Фабрика, а не готовий об'єкт: лише створене контейнером він сам і звільняє, як справжнє з'єднання.
        builder.Services.AddSingleton(_ => _connection);
        return builder.Build();
    }
}
