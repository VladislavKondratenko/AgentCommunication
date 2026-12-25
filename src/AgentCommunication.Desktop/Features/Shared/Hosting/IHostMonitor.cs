namespace AgentCommunication.Desktop.Features.Shared.Hosting;

/// <summary>Стежить за фоновим процесом: опитує його за розкладом і одразу після дії людини.</summary>
internal interface IHostMonitor
{
    public event EventHandler<HostSnapshot>? Refreshed;
    /// <summary>Відкрите вікно стежить щосекунди; схованому досить рідких опитувань для значка в треї.</summary>
    public PollPace Pace { get; set; }
    public ValueTask FetchAsync(CancellationToken cancellationToken);
    public ValueTask WatchAsync(CancellationToken cancellationToken);
}
