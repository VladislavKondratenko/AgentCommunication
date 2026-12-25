namespace AgentCommunication.Desktop.Features.Shared.Hosting;

/// <summary>Стежить за фоновим процесом: опитує його за розкладом і одразу після дії людини.</summary>
internal interface IHostMonitor
{
    public event EventHandler<HostSnapshot>? Refreshed;
    public ValueTask FetchAsync(CancellationToken cancellationToken);
    public ValueTask WatchAsync(CancellationToken cancellationToken);
}
