using CommunityToolkit.Mvvm.ComponentModel;

namespace AgentCommunication.Desktop.Features.Shared.Hosting;

/// <summary>Екран, дії якого йдуть у фоновий процес; помилку показує сам екран.</summary>
internal abstract class HostScreenViewModel : ObservableObject
{
    private readonly IHostActionRunner _runner;

    private string? _actionErrorText;
    private string? _statusErrorText;

    protected HostScreenViewModel(IHostActionRunner runner)
    {
        _runner = runner;
    }

    public string? ErrorText => _actionErrorText ?? _statusErrorText;

    protected async ValueTask<bool> RunAsync(Func<CancellationToken, ValueTask> action, CancellationToken cancellationToken)
    {
        string? errorText = await _runner.RunAsync(action, cancellationToken);
        ReportActionError(errorText);
        return errorText is null;
    }

    protected void ReportActionError(string? errorText)
    {
        _actionErrorText = errorText;
        OnPropertyChanged(nameof(ErrorText));
    }

    protected void ReportStatusError(string? errorText)
    {
        _statusErrorText = errorText;
        OnPropertyChanged(nameof(ErrorText));
    }
}
