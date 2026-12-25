using AgentCommunication.Host.Features.Projects.Storage;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AgentCommunication.Host.Features.Projects.Hooks;

/// <summary>Після оновлення утиліти на старті оновлює хуки й скіл в усіх проєктах, де їх увімкнено (X41).</summary>
internal sealed class HookUpdateWorker : BackgroundService
{
    private readonly IProjectStore _store;
    private readonly IHookInstaller _installer;
    private readonly ILogger<HookUpdateWorker> _logger;

    public HookUpdateWorker(IProjectStore store, IHookInstaller installer, ILogger<HookUpdateWorker> logger)
    {
        _store = store;
        _installer = installer;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            foreach (ProjectSettings project in _store.GetProjects())
            {
                await UpdateProjectAsync(project.Folder, stoppingToken);
            }
        }
        catch (Exception exception) when (stoppingToken.IsCancellationRequested is false)
        {
            // Виняток із BackgroundService зупинив би весь процес; про пошкоджений список людині скаже вікно.
            _logger.LogWarning(exception, "Не вдалося перевірити хуки й скіли проєктів");
        }
    }

    private async ValueTask UpdateProjectAsync(string root, CancellationToken cancellationToken)
    {
        try
        {
            await _installer.UpdateAsync(root, cancellationToken);
        }
        catch (Exception exception) when (cancellationToken.IsCancellationRequested is false)
        {
            // Шлях до репозиторію в журнал не пишемо (A15).
            _logger.LogWarning(exception, "Не вдалося оновити хуки чи скіл в одному з проєктів");
        }
    }
}
