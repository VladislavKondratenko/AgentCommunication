using System.Collections.Concurrent;
using System.IO.Pipes;
using System.Text;
using System.Text.Json;
using AgentCommunication.Protocol.Agents;
using AgentCommunication.Protocol.Channel;
using AgentCommunication.Protocol.Client;
using AgentCommunication.Protocol.Server;
using AgentCommunication.Protocol.Window;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NSubstitute;

namespace AgentCommunication.Protocol.Tests.Mocks;

/// <summary>Справжній канал у межах процесу: підставні лише реалізації Host і запуск процесу.</summary>
internal sealed class TestChannel : IAsyncDisposable
{
    private static readonly TimeSpan _testTimeout = TimeSpan.FromSeconds(30);

    private readonly CancellationTokenSource _timeout = new(_testTimeout);
    private readonly CancellationTokenSource _serverStopping = new();
    private readonly string _folder = Directory.CreateTempSubdirectory("agentcomm-test-").FullName;
    private readonly ServiceProvider _serverServices;
    private readonly ServiceProvider _clientServices;

    private Task _serverRunning = Task.CompletedTask;

    public TestChannel()
    {
        Options = ChannelOptionsBuilder.Build(_folder, hostPath: null) with
        {
            StartupTimeout = TimeSpan.FromSeconds(2),
        };
        _serverServices = BuildServerServices();
        _clientServices = BuildClientServices();
        AgentClient = _clientServices.GetRequiredService<IAgentHost>();
        WindowClient = _clientServices.GetRequiredService<IWindowHost>();
        ControlClient = _clientServices.GetRequiredService<IHostControl>();
    }

    public ChannelOptions Options { get; }
    public IAgentHost AgentHost { get; } = Substitute.For<IAgentHost>();
    public IWindowHost WindowHost { get; } = Substitute.For<IWindowHost>();
    public IHostControl HostControl { get; } = Substitute.For<IHostControl>();
    public IHostLauncher Launcher { get; } = Substitute.For<IHostLauncher>();
    public ConcurrentQueue<string> LogMessages { get; } = [];
    public IAgentHost AgentClient { get; }
    public IWindowHost WindowClient { get; }
    public IHostControl ControlClient { get; }
    public CancellationToken Token => _timeout.Token;

    public void StartServer()
    {
        _serverRunning = RunServerAsync(_serverStopping.Token).AsTask();
    }

    public ValueTask RunServerAsync(CancellationToken cancellationToken)
    {
        IProtocolServer server = _serverServices.GetRequiredService<IProtocolServer>();

        return server.RunAsync(cancellationToken);
    }

    public async ValueTask StopServerAsync(CancellationToken cancellationToken)
    {
        await _serverStopping.CancelAsync();
        await _serverRunning.WaitAsync(cancellationToken);
    }

    public async ValueTask<NamedPipeClientStream> OpenRawAsync(CancellationToken cancellationToken)
    {
        NamedPipeClientStream stream = new(".", Options.PipeName, PipeDirection.InOut, PipeOptions.Asynchronous);
        await stream.ConnectAsync(cancellationToken);

        return stream;
    }

    public async ValueTask<ChannelResponse?> SendRawAsync(string line, CancellationToken cancellationToken)
    {
        await using NamedPipeClientStream stream = await OpenRawAsync(cancellationToken);
        byte[] request = Encoding.UTF8.GetBytes($"{line}\n");
        Task writing = WriteIgnoringCloseAsync(stream, request, cancellationToken).AsTask();
        byte[] response = await ChannelLine.ReadAsync(stream, ChannelLimits.MaximumResponseBytes, cancellationToken);
        await writing;

        return JsonSerializer.Deserialize<ChannelResponse>(response, ChannelJson.Options);
    }

    public async ValueTask DisposeAsync()
    {
        await StopServerAsync(CancellationToken.None);
        await _clientServices.DisposeAsync();
        await _serverServices.DisposeAsync();
        _serverStopping.Dispose();
        _timeout.Dispose();
        Directory.Delete(_folder, recursive: true);
    }

    private static async ValueTask WriteIgnoringCloseAsync(
        NamedPipeClientStream stream,
        byte[] request,
        CancellationToken cancellationToken)
    {
        try
        {
            await stream.WriteAsync(request, cancellationToken);
        }
        catch (IOException)
        {
            // Сервер може відмовити, не дочитавши завеликий запит.
        }
    }

    private ServiceProvider BuildServerServices()
    {
        ServiceCollection services = new();
        services.AddSingleton(Options);
        services.AddSingleton(AgentHost);
        services.AddSingleton(WindowHost);
        services.AddSingleton(HostControl);
        services.AddSingleton(LogMessages);
        services.AddSingleton(typeof(ILogger<>), typeof(RecordingLogger<>));
        services.AddProtocolServer();

        return services.BuildServiceProvider();
    }

    private ServiceProvider BuildClientServices()
    {
        ServiceCollection services = new();
        services.AddSingleton(Options);
        services.AddProtocolClient();
        services.AddSingleton(Launcher);

        return services.BuildServiceProvider();
    }
}
