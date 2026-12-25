using System.Globalization;
using AgentCommunication.Domain.Connection;
using AgentCommunication.Domain.Projects;
using AgentCommunication.Protocol.Window;

namespace AgentCommunication.Desktop.Features.Shared.Hosting;

internal sealed class HostMonitor : IHostMonitor, IDisposable
{
    private static readonly TimeSpan WindowInterval = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan TrayInterval = TimeSpan.FromSeconds(10);

    private readonly IWindowHost _host;
    private readonly IHostActionRunner _runner;
    private readonly TimeProvider _timeProvider;
    // Опитування за розкладом і після дії не накладаються: інакше старіша відповідь могла б затерти новішу.
    private readonly SemaphoreSlim _refreshLock = new(1, 1);

    private PollPace _pace = PollPace.Window;
    private PeriodicTimer? _timer;

    public HostMonitor(IWindowHost host, IHostActionRunner runner, TimeProvider timeProvider)
    {
        _host = host;
        _runner = runner;
        _timeProvider = timeProvider;
    }

    public event EventHandler<HostSnapshot>? Refreshed;

    public PollPace Pace
    {
        get => _pace;
        set
        {
            _pace = value;
            if (_timer is not null)
            {
                _timer.Period = FindInterval(value);
            }
        }
    }

    public async ValueTask FetchAsync(CancellationToken cancellationToken)
    {
        // Опитування триває все життя вікна й пам'ятає мову, з якою почалося, а людина могла її змінити (X27).
        CultureInfo.CurrentUICulture = CultureInfo.DefaultThreadCurrentUICulture ?? CultureInfo.CurrentUICulture;

        await _refreshLock.WaitAsync(cancellationToken);
        try
        {
            HostSnapshot snapshot = await LoadSnapshotAsync(cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            Refreshed?.Invoke(this, snapshot);
        }
        finally
        {
            _refreshLock.Release();
        }
    }

    public async ValueTask WatchAsync(CancellationToken cancellationToken)
    {
        try
        {
            await WatchCoreAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Вікно закрито: стежити більше нема за чим.
        }
    }

    public void Dispose() => _refreshLock.Dispose();

    private static TimeSpan FindInterval(PollPace pace) => pace == PollPace.Tray ? TrayInterval : WindowInterval;

    private async ValueTask WatchCoreAsync(CancellationToken cancellationToken)
    {
        TimeSpan interval = FindInterval(_pace);
        using PeriodicTimer timer = new(interval, _timeProvider);
        _timer = timer;
        do
        {
            await FetchAsync(cancellationToken);
        }
        while (await timer.WaitForNextTickAsync(cancellationToken));
    }

    private async ValueTask<HostSnapshot> LoadSnapshotAsync(CancellationToken cancellationToken)
    {
        HostSnapshot snapshot = new();
        string? errorText = await _runner.RunAsync(LoadAsync, cancellationToken);

        return errorText is null ? snapshot : new() { ErrorText = errorText };

        async ValueTask LoadAsync(CancellationToken token)
        {
            ConnectionStatus connection = await _host.GetConnectionAsync(token);
            IReadOnlyList<ProjectSummary> projects = await _host.GetProjectsAsync(token);
            snapshot = new() { Connection = connection, Projects = projects };
        }
    }
}
