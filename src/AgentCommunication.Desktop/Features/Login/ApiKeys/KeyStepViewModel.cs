using AgentCommunication.Desktop.Features.Shared.Dialogs;
using AgentCommunication.Desktop.Features.Shared.Hosting;
using AgentCommunication.Desktop.Features.Shared.Languages;
using AgentCommunication.Desktop.Features.Shared.Themes;
using AgentCommunication.Desktop.Resources;
using AgentCommunication.Domain.Connection;
using AgentCommunication.Protocol.Window;
using CommunityToolkit.Mvvm.Input;

namespace AgentCommunication.Desktop.Features.Login.ApiKeys;

internal sealed class KeyStepViewModel : LoginStepViewModel
{
    // Назви для форми my.telegram.org погодила людина; їх не перекладаємо.
    private const string ShortNameValue = "agentcomm";

    private static readonly Uri KeyPageAddress = new("https://my.telegram.org/apps");

    private readonly IWindowHost _host;
    private readonly IHostMonitor _monitor;
    private readonly IApiKeyParser _parser;
    private readonly ILinkOpener _linkOpener;
    private readonly ILoginEntrySelector _entrySelector;

    private string _apiId = string.Empty;
    private string _apiHash = string.Empty;
    private bool _isHelpOpen;

    public KeyStepViewModel(
        IWindowHost host,
        IHostMonitor monitor,
        IHostActionRunner runner,
        IApiKeyParser parser,
        ILinkOpener linkOpener,
        IClipboardWriter clipboard,
        ILoginEntrySelector entrySelector,
        LanguagePickerViewModel languagePicker,
        ThemePickerViewModel themePicker)
        : base(runner)
    {
        _host = host;
        _monitor = monitor;
        _parser = parser;
        _linkOpener = linkOpener;
        _entrySelector = entrySelector;
        LanguagePicker = languagePicker;
        ThemePicker = themePicker;
        AppTitle = new(Product.Name, clipboard, runner);
        ShortName = new(ShortNameValue, clipboard, runner);
        OpenKeyPageCommand = new(OpenKeyPageAsync);
        SubmitCommand = new(SubmitAsync);
        ReturnCommand = new RelayCommand(entrySelector.Reset);
    }

    public LanguagePickerViewModel LanguagePicker { get; }
    public ThemePickerViewModel ThemePicker { get; }
    public CopyableValueViewModel AppTitle { get; }
    public CopyableValueViewModel ShortName { get; }
    public AsyncCommand OpenKeyPageCommand { get; }
    public AsyncCommand SubmitCommand { get; }
    public IRelayCommand ReturnCommand { get; }

    // Повертатися є куди, лише коли ключ уже є і людина відкрила цей екран сама.
    public bool CanReturn => _entrySelector.Entry == LoginEntry.ApiKey;

    public bool IsHelpOpen
    {
        get => _isHelpOpen;
        set => SetProperty(ref _isHelpOpen, value);
    }

    public string ApiId
    {
        get => _apiId;
        set => SetProperty(ref _apiId, value);
    }

    public string ApiHash
    {
        get => _apiHash;
        set => SetProperty(ref _apiHash, value);
    }

    private async ValueTask OpenKeyPageAsync(CancellationToken cancellationToken)
    {
        IsHelpOpen = true;
        bool isOpened = await _linkOpener.OpenAsync(KeyPageAddress, cancellationToken);
        string? errorText = isOpened ? null : Texts.KeyLinkError;
        ReportActionError(errorText);
    }

    private async ValueTask SubmitAsync(CancellationToken cancellationToken)
    {
        ApiKeyParseResult result = _parser.Parse(ApiId, ApiHash);
        if (result.Key is not { } key)
        {
            ReportActionError(result.ErrorText);
            return;
        }

        bool isStarted = await RunAsync(token => _host.StartLoginAsync(key, token), cancellationToken);
        ApiId = string.Empty;
        ApiHash = string.Empty;

        if (isStarted)
        {
            // Спершу свіжий стан: зі старим «підключено» вікно на мить повернулося б до проєктів.
            await _monitor.FetchAsync(cancellationToken);
            _entrySelector.Select(LoginEntry.NewLogin);
        }
    }
}
