using Velopack;
using Velopack.Sources;

namespace AgentCommunication.Desktop.Features.Updates;

internal sealed class VelopackUpdateClient : IUpdateClient
{
    private const string RepositoryUrl = "https://github.com/VladislavKondratenko/AgentCommunication";

    // Зокрема пробні релізи: так само вибирає версію й команда встановлення (X37).
    private readonly UpdateManager _manager = new(new GithubSource(RepositoryUrl, accessToken: null, prerelease: true));

    private UpdateInfo? _update;
    // Окремо від знайденої: перевірка за розкладом могла завершитися вже під час завантаження.
    private UpdateInfo? _loadedUpdate;

    public async ValueTask<string?> FindNewVersionAsync(CancellationToken cancellationToken)
    {
        if (_manager.IsInstalled is false)
        {
            return null;
        }

        _update = await _manager.CheckForUpdatesAsync().WaitAsync(cancellationToken);
        return _update?.TargetFullRelease.Version.ToString();
    }

    public async ValueTask LoadUpdateAsync(IProgress<int> progress, CancellationToken cancellationToken)
    {
        UpdateInfo update = _update ?? throw new InvalidOperationException("Спершу треба знайти нову версію.");
        await _manager.DownloadUpdatesAsync(update, progress.Report, cancellationToken);
        _loadedUpdate = update;
    }

    public void ApplyAndRestart()
    {
        UpdateInfo update = _loadedUpdate ?? throw new InvalidOperationException("Спершу треба завантажити нову версію.");
        _manager.ApplyUpdatesAndRestart(update.TargetFullRelease);
    }
}
