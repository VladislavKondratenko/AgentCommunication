using AgentCommunication.Desktop.Features.Shared.Hosting;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AgentCommunication.Desktop.Features.Shell;

/// <summary>Фоновий процес не відповідає.</summary>
internal sealed class UnavailableViewModel : ObservableObject
{
    private string? _errorText;

    public UnavailableViewModel(IHostMonitor monitor)
    {
        TryAgainCommand = new(monitor.FetchAsync);
    }

    public AsyncCommand TryAgainCommand { get; }

    public string? ErrorText
    {
        get => _errorText;
        set => SetProperty(ref _errorText, value);
    }
}
