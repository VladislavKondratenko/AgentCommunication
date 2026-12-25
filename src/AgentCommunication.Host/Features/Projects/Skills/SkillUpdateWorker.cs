using AgentCommunication.Host.Features.Projects.Hooks;
using AgentCommunication.Host.Features.Projects.Storage;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AgentCommunication.Host.Features.Projects.Skills;

/// <summary>Після оновлення утиліти на старті доставляє новий скіл у проєкти з хуками, зокрема підключені до його появи.</summary>
internal sealed class SkillUpdateWorker : BackgroundService
{
    private readonly IProjectStore _store;
    private readonly IHookInstaller _installer;
    private readonly ILogger<SkillUpdateWorker> _logger;

    public SkillUpdateWorker(IProjectStore store, IHookInstaller installer, ILogger<SkillUpdateWorker> logger)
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
                await UpdateSkillAsync(project.Folder, stoppingToken);
            }
        }
        catch (Exception exception) when (stoppingToken.IsCancellationRequested is false)
        {
            // Виняток із BackgroundService зупинив би весь процес; про пошкоджений список людині скаже вікно.
            _logger.LogWarning(exception, "Не вдалося перевірити скіли проєктів");
        }
    }

    private async ValueTask UpdateSkillAsync(string root, CancellationToken cancellationToken)
    {
        try
        {
            await _installer.UpdateSkillAsync(root, cancellationToken);
        }
        catch (Exception exception) when (cancellationToken.IsCancellationRequested is false)
        {
            // Шлях до репозиторію в журнал не пишемо (A15).
            _logger.LogWarning(exception, "Не вдалося оновити скіл в одному з проєктів");
        }
    }
}
