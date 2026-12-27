using AgentCommunication.Desktop.Features.Shared.Hosting;
using AgentCommunication.Desktop.Features.Shared.Languages;
using AgentCommunication.Desktop.Resources;
using AgentCommunication.Protocol.Updates;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AgentCommunication.Desktop.Features.Updates;

/// <summary>Плашка про нову версію (X42): видно її лише тоді, коли версія справді є.</summary>
internal sealed class UpdateViewModel : ObservableObject
{
    private const int Downloaded = 100;

    // Один легкий запит; без ключа GitHub дозволяє з однієї адреси 60 на годину, а за нею може бути весь офіс.
    private static readonly TimeSpan CheckInterval = TimeSpan.FromHours(1);

    private readonly IUpdateClient _client;
    private readonly IVersionNews _versionNews;
    private readonly IHostVersionKeeper _versionKeeper;
    private readonly IHostActionRunner _runner;
    private readonly TimeProvider _timeProvider;

    private string? _version;
    private string? _postponedVersion;
    private int? _progress;
    private bool _isFailed;

    public UpdateViewModel(
        IUpdateClient client,
        IVersionNews versionNews,
        IHostVersionKeeper versionKeeper,
        IHostActionRunner runner,
        ILanguageSwitcher languageSwitcher,
        TimeProvider timeProvider)
    {
        _client = client;
        _versionNews = versionNews;
        _versionKeeper = versionKeeper;
        _runner = runner;
        _timeProvider = timeProvider;
        UpdateCommand = new AsyncCommand(UpdateAsync);
        PostponeCommand = new RelayCommand(CloseBanner);
        languageSwitcher.Changed += (_, _) => OnPropertyChanged(string.Empty);
    }

    public AsyncCommand UpdateCommand { get; }
    public IRelayCommand PostponeCommand { get; }
    public string? NewVersion => _version;
    public bool IsVisible => _version is not null && _version != _postponedVersion;
    public bool IsUpdating => _progress is not null;
    public bool IsFailed => _isFailed;
    public string Title => Texts.FormatUpdateTitle(Version);
    public string UpdateText => Texts.UpdateNow;
    public string PostponeText => Texts.UpdateLater;

    public string Details => _progress switch
    {
        null => _isFailed ? Texts.UpdateFailed : Texts.UpdateHint,
        Downloaded => Texts.UpdateInstalling,
        _ => Texts.FormatUpdateDownloading(_progress),
    };

    private string Version => _version ?? string.Empty;

    public async ValueTask WatchAsync(CancellationToken cancellationToken)
    {
        try
        {
            using PeriodicTimer timer = new(CheckInterval, _timeProvider);
            do
            {
                await CheckAsync(cancellationToken);
            }
            while (await timer.WaitForNextTickAsync(cancellationToken));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Програму закрито.
        }
    }

    /// <summary>
    /// Перевірка на прохання людини: знайдене показується, навіть якщо раніше натиснули «Пізніше». False — не вдалося дізнатися.
    /// </summary>
    public async ValueTask<bool> CheckNowAsync(CancellationToken cancellationToken)
    {
        if (UpdateCommand.IsRunning)
        {
            return true;
        }

        _postponedVersion = null;
        string? errorText = await _runner.RunAsync(FindVersionAsync, cancellationToken);
        OnPropertyChanged(string.Empty);
        return errorText is null;
    }

    private async ValueTask CheckAsync(CancellationToken cancellationToken)
    {
        if (UpdateCommand.IsRunning)
        {
            return;
        }

        // Немає інтернету чи GitHub відмовив — мовчимо: людина нічого не просила, а наступна перевірка буде сама.
        await _runner.RunAsync(FindVersionAsync, cancellationToken);
    }

    private async ValueTask FindVersionAsync(CancellationToken cancellationToken)
    {
        string? version = await _client.FindNewVersionAsync(cancellationToken);
        _isFailed = _isFailed && version == _version;
        _version = version;
        OnPropertyChanged(string.Empty);
        // Після плашки: якщо записати не вдасться, людина однаково побачить її у вікні.
        await _versionNews.SaveAsync(version, cancellationToken);
    }

    // «Пізніше» — до наступного запуску програми або до ще новішої версії.
    private void CloseBanner()
    {
        _postponedVersion = _version;
        OnPropertyChanged(string.Empty);
    }

    private async ValueTask UpdateAsync(CancellationToken cancellationToken)
    {
        _isFailed = false;
        SetProgress(0);
        string? errorText = await _runner.RunAsync(ApplyUpdateAsync, cancellationToken);
        _isFailed = errorText is not null;
        SetProgress(null);
    }

    private async ValueTask ApplyUpdateAsync(CancellationToken cancellationToken)
    {
        Progress<int> progress = new(ReportProgress);
        await _client.LoadUpdateAsync(progress, cancellationToken);
        SetProgress(Downloaded);

        // Скачане вже перевірено: зупиняти агентів раніше означало б лишити їх без зв'язку через обрив завантаження.
        await _versionKeeper.StopForUpdateAsync(Version, cancellationToken);
        _client.ApplyAndRestart();
    }

    // Звістка про поступ може прийти вже після завершення.
    private void ReportProgress(int percent)
    {
        if (IsUpdating)
        {
            SetProgress(percent);
        }
    }

    private void SetProgress(int? percent)
    {
        _progress = percent;
        OnPropertyChanged(string.Empty);
    }
}
