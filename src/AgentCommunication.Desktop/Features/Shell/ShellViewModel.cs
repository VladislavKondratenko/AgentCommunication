using AgentCommunication.Desktop.Features.Login;
using AgentCommunication.Desktop.Features.Shared.Hosting;
using AgentCommunication.Desktop.Features.Shared.Languages;
using AgentCommunication.Desktop.Features.Updates;
using AgentCommunication.Desktop.Features.Workspace;
using AgentCommunication.Domain.Connection;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AgentCommunication.Desktop.Features.Shell;

/// <summary>Обирає, що показує вікно: майстер підключення, робочу частину чи недоступність фонового процесу.</summary>
internal sealed class ShellViewModel : ObservableObject
{
    private readonly LoginViewModel _login;
    private readonly WorkspaceViewModel _workspace;
    private readonly UnavailableViewModel _unavailable;
    private readonly ILoginEntrySelector _entrySelector;

    private HostSnapshot _snapshot = new();
    private object? _content;
    private bool _isUnloaded;

    public ShellViewModel(
        IHostMonitor monitor,
        LoginViewModel login,
        WorkspaceViewModel workspace,
        UnavailableViewModel unavailable,
        ILoginEntrySelector entrySelector,
        ILanguageSwitcher languageSwitcher,
        UpdateViewModel update)
    {
        _login = login;
        _workspace = workspace;
        _unavailable = unavailable;
        _entrySelector = entrySelector;
        _content = login;
        Update = update;
        monitor.Refreshed += (_, snapshot) => Apply(snapshot);
        entrySelector.Changed += (_, _) => Apply(_snapshot);
        languageSwitcher.Changed += (_, _) => ReopenContent();
    }

    public UpdateViewModel Update { get; }

    public object? Content
    {
        get => _content;
        private set => SetProperty(ref _content, value);
    }

    // Вікно сховано в трей: QR-код, код входу, пароль і ключ не мають чекати там на того, хто відкриє його наступним.
    public void Unload()
    {
        _isUnloaded = true;
        _entrySelector.Reset();
        _login.Reset();
    }

    // Вміст оновить наступне опитування.
    public void Resume() => _isUnloaded = false;

    // Тексти читаються, коли екран будується: новий вигляд над тією самою моделлю дає нову мову без втрати введеного.
    private void ReopenContent()
    {
        object? content = Content;
        Content = null;
        Content = content;
    }

    private void Apply(HostSnapshot snapshot)
    {
        if (_isUnloaded is false)
        {
            _snapshot = snapshot;
            OpenContent(snapshot);
        }
    }

    private void OpenContent(HostSnapshot snapshot)
    {
        if (snapshot.Connection is not { } connection)
        {
            _unavailable.ErrorText = snapshot.ErrorText;
            Content = _unavailable;
            return;
        }

        if (connection.State == ConnectionState.Connected && _entrySelector.Entry != LoginEntry.ApiKey)
        {
            OpenWorkspace(snapshot);
            return;
        }

        // Обрив зв'язку процес відновлює сам: він не викидає людину на майстер підключення.
        bool isInterrupted = connection.State is ConnectionState.Connecting or ConnectionState.Failed;
        if (isInterrupted && Content == _workspace && _entrySelector.Entry == LoginEntry.None)
        {
            _workspace.ApplyDisconnected(snapshot);
            return;
        }

        OpenLogin(connection);
    }

    private void OpenWorkspace(HostSnapshot snapshot)
    {
        _entrySelector.Reset();
        _login.Reset();
        _workspace.Apply(snapshot);
        Content = _workspace;
    }

    private void OpenLogin(ConnectionStatus connection)
    {
        // Номер надіслано: далі крок знову визначає стан, а «Назад» веде до QR-коду.
        if (connection.State != ConnectionState.WaitingForQrScan && _entrySelector.Entry == LoginEntry.Phone)
        {
            _entrySelector.Select(LoginEntry.NewLogin);
        }

        _login.Apply(connection);
        if (_entrySelector.Entry != LoginEntry.ApiKey)
        {
            _workspace.Reset();
        }

        Content = _login;
    }
}
