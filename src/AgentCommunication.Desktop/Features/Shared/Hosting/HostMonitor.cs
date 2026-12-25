using System.Globalization;
using AgentCommunication.Domain.Connection;
using AgentCommunication.Domain.Projects;
using AgentCommunication.Protocol.Window;

namespace AgentCommunication.Desktop.Features.Shared.Hosting;

internal sealed class HostMonitor : IHostMonitor, IDisposable
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(1);

    private readonly IWindowHost _host;
    private readonly IHostActionRunner _runner;
    private readonly TimeProvider _timeProvider;
    // Опитування за розкладом і після дії не накладаються: інакше старіша відповідь могла б затерти новішу.
    private readonly SemaphoreSlim _refreshLock = new(1, 1);

    public HostMonitor(IWindowHost host, IHostActionRunner runner, TimeProvider timeProvider)
    {
        _host = host;
        _runner = runner;
        _timeProvider = timeProvider;
    }

    public event EventHandler<HostSnapshot>? Refreshed;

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

    private async ValueTask WatchCoreAsync(CancellationToken cancellationToken)
    {
        using PeriodicTimer timer = new(PollInterval, _timeProvider);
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
