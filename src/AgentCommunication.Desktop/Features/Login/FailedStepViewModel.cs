using AgentCommunication.Desktop.Features.Shared.Hosting;
using AgentCommunication.Protocol.Window;
using CommunityToolkit.Mvvm.Input;

namespace AgentCommunication.Desktop.Features.Login;

internal sealed class FailedStepViewModel : LoginStepViewModel
{
    private readonly IWindowHost _host;
    private readonly IHostMonitor _monitor;

    public FailedStepViewModel(
        IWindowHost host,
        IHostMonitor monitor,
        IHostActionRunner runner,
        ILoginEntrySelector entrySelector)
        : base(runner)
    {
        _host = host;
        _monitor = monitor;
        StartAgainCommand = new(StartAgainAsync);
        ReplaceKeyCommand = new RelayCommand(() => entrySelector.Select(LoginEntry.ApiKey));
    }

    public AsyncCommand StartAgainCommand { get; }
    public IRelayCommand ReplaceKeyCommand { get; }

    private async ValueTask StartAgainAsync(CancellationToken cancellationToken)
    {
        bool isReset = await RunAsync(_host.ResetLoginAsync, cancellationToken);
        if (isReset)
        {
            await _monitor.FetchAsync(cancellationToken);
        }
    }
}
