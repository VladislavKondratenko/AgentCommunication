using AgentCommunication.Desktop.Features.Shared.Hosting;
using AgentCommunication.Desktop.Features.Shared.Languages;
using AgentCommunication.Domain.Connection;
using AgentCommunication.Protocol.Window;

namespace AgentCommunication.Desktop.Features.Tray;

/// <summary>Стан значка й спільна пауза; працює й тоді, коли вікно сховане.</summary>
internal sealed class TrayViewModel : HostScreenViewModel
{
    private const string ProductName = "AgentCommunication";

    private readonly IWindowHost _host;
    private readonly IHostMonitor _monitor;

    // До першої відповіді фонового процесу стан невідомий, а не «немає зв'язку».
    private HostSnapshot _snapshot = new() { Connection = new() { State = ConnectionState.Unknown } };

    public TrayViewModel(
        IWindowHost host,
        IHostMonitor monitor,
        IHostActionRunner runner,
        ILanguageSwitcher languageSwitcher)
        : base(runner)
    {
        _host = host;
        _monitor = monitor;
        PauseForAll = new(false, SavePauseForAllAsync);
        PauseForAll.PropertyChanged += (_, _) => OnPropertyChanged(nameof(PauseForAll));
        monitor.Refreshed += (_, snapshot) => Apply(snapshot);
        languageSwitcher.Changed += (_, _) => OnPropertyChanged(string.Empty);
    }

    public HostSetting<bool> PauseForAll { get; }
    public string ToolTipText => $"{ProductName} — {TrayStateText.Format(_snapshot)}";
    public bool CanPauseForAll => _snapshot.Connection?.State == ConnectionState.Connected && _snapshot.Projects.Count > 0;

    public void ClearError() => ReportActionError(null);

    private void Apply(HostSnapshot snapshot)
    {
        _snapshot = snapshot;
        PauseForAll.Apply(snapshot.IsEveryProjectPaused);
        OnPropertyChanged(string.Empty);
    }

    private async ValueTask<bool> SavePauseForAllAsync(bool isPaused, CancellationToken cancellationToken)
    {
        bool isSaved = await RunAsync(token => _host.UpdatePauseForAllAsync(isPaused, token), cancellationToken);
        if (isSaved)
        {
            await _monitor.FetchAsync(cancellationToken);
        }

        return isSaved;
    }
}
