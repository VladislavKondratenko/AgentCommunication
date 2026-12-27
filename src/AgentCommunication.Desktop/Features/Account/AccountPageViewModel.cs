using AgentCommunication.Desktop.Features.Login;
using AgentCommunication.Desktop.Features.Shared.Dialogs;
using AgentCommunication.Desktop.Features.Shared.Hosting;
using AgentCommunication.Desktop.Features.Shared.Languages;
using AgentCommunication.Desktop.Features.Shared.Themes;
using AgentCommunication.Desktop.Features.Updates;
using AgentCommunication.Desktop.Resources;
using AgentCommunication.Domain.Connection;
using AgentCommunication.Protocol.Versions;
using AgentCommunication.Protocol.Window;

namespace AgentCommunication.Desktop.Features.Account;

internal sealed class AccountPageViewModel : HostScreenViewModel
{
    private readonly IWindowHost _host;
    private readonly IHostMonitor _monitor;
    private readonly IConfirmationDialog _confirmationDialog;
    private readonly ILoginEntrySelector _entrySelector;

    private HostSnapshot _snapshot = new();

    public AccountPageViewModel(
        IWindowHost host,
        IHostMonitor monitor,
        IHostActionRunner runner,
        IConfirmationDialog confirmationDialog,
        ILoginEntrySelector entrySelector,
        LanguagePickerViewModel languagePicker,
        ThemePickerViewModel themePicker,
        UpdateCheckViewModel updateCheck)
        : base(runner)
    {
        _host = host;
        _monitor = monitor;
        _confirmationDialog = confirmationDialog;
        _entrySelector = entrySelector;
        LanguagePicker = languagePicker;
        ThemePicker = themePicker;
        UpdateCheck = updateCheck;
        PauseForAll = new(false, SavePauseForAllAsync);
        CloseSessionCommand = new(CloseSessionAsync);
        ReplaceKeyCommand = new(ReplaceKeyAsync);
    }

    public LanguagePickerViewModel LanguagePicker { get; }
    public ThemePickerViewModel ThemePicker { get; }
    public UpdateCheckViewModel UpdateCheck { get; }
    public HostSetting<bool> PauseForAll { get; }
    public AsyncCommand CloseSessionCommand { get; }
    public AsyncCommand ReplaceKeyCommand { get; }

    public bool IsConnected => _snapshot.Connection?.State == ConnectionState.Connected;
    public string StateText => ConnectionText.Format(_snapshot.Connection);
    public string? AccountName => _snapshot.Connection?.AccountName;
    public string KeyDetails => $"api_id {_snapshot.Connection?.MaskedApiId}";
    public string VersionText => Texts.FormatVersion(ProgramVersion.Current);
    public bool HasProjects => _snapshot.Projects.Count > 0;

    public void Apply(HostSnapshot snapshot)
    {
        _snapshot = snapshot;
        PauseForAll.Apply(snapshot.IsEveryProjectPaused);
        ReportStatusError(snapshot.Connection?.ErrorText);
        OnPropertyChanged(string.Empty);
    }

    private async ValueTask<bool> SavePauseForAllAsync(bool isPaused, CancellationToken cancellationToken)
    {
        return await SaveAsync(token => _host.UpdatePauseForAllAsync(isPaused, token), cancellationToken);
    }

    private async ValueTask CloseSessionAsync(CancellationToken cancellationToken)
    {
        ConfirmationRequest request = new()
        {
            Title = Texts.SignOutConfirmTitle,
            Text = Texts.SignOutConfirmText,
            ActionText = Texts.SignOut,
        };

        bool isConfirmed = await _confirmationDialog.ConfirmAsync(request, cancellationToken);
        if (isConfirmed)
        {
            await CloseSessionCoreAsync(cancellationToken);
        }
    }

    private async ValueTask CloseSessionCoreAsync(CancellationToken cancellationToken)
    {
        bool isClosed = await SaveAsync(_host.CloseSessionAsync, cancellationToken);
        if (isClosed)
        {
            _entrySelector.Select(LoginEntry.NewLogin);
        }
    }

    private async ValueTask ReplaceKeyAsync(CancellationToken cancellationToken)
    {
        ConfirmationRequest request = new()
        {
            Title = Texts.ReplaceKeyConfirmTitle,
            Text = Texts.ReplaceKeyConfirmText,
            ActionText = Texts.ReplaceKey,
        };

        bool isConfirmed = await _confirmationDialog.ConfirmAsync(request, cancellationToken);
        if (isConfirmed)
        {
            _entrySelector.Select(LoginEntry.ApiKey);
        }
    }

    private async ValueTask<bool> SaveAsync(Func<CancellationToken, ValueTask> action, CancellationToken cancellationToken)
    {
        bool isSaved = await RunAsync(action, cancellationToken);
        if (isSaved)
        {
            await _monitor.FetchAsync(cancellationToken);
        }

        return isSaved;
    }
}
