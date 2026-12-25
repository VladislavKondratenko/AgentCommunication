using Microsoft.Extensions.Logging;

namespace AgentCommunication.Host.Features.Projects.Hooks;

internal sealed class HookSwitcher : IHookSwitcher
{
    private readonly IHookInstaller _installer;
    private readonly ILogger<HookSwitcher> _logger;

    public HookSwitcher(IHookInstaller installer, ILogger<HookSwitcher> logger)
    {
        _installer = installer;
        _logger = logger;
    }

    public async ValueTask ApplyAsync(
        HookChange change, Func<CancellationToken, ValueTask> saveAsync, CancellationToken cancellationToken)
    {
        bool wereInstalled = await _installer.HasHooksAsync(change.Folder, cancellationToken);
        await UpdateHooksAsync(change, cancellationToken);
        try
        {
            await saveAsync(cancellationToken);
        }
        catch
        {
            if (wereInstalled != change.ShouldInstall)
            {
                HookChange previous = change with { ShouldInstall = wereInstalled };
                await RestoreAsync(previous);
            }

            throw;
        }
    }

    // Без токена: скасований запит теж не повинен лишити зміну наполовину.
    private async ValueTask RestoreAsync(HookChange previous)
    {
        try
        {
            ValueTask restoring = previous.ShouldInstall
                ? _installer.RestoreHooksAsync(previous.Folder, CancellationToken.None)
                : _installer.RemoveHooksAsync(previous.Folder, CancellationToken.None);
            await restoring;
        }
        catch (Exception exception)
        {
            // Людині важливіша причина, чому не збережено; ця помилка її сховала б.
            _logger.LogError(exception, "Не вдалося повністю повернути попередній стан хуків і скіла");
        }
    }

    private ValueTask UpdateHooksAsync(HookChange change, CancellationToken cancellationToken)
    {
        return change.ShouldInstall
            ? _installer.AddHooksAsync(change.Folder, cancellationToken)
            : _installer.RemoveHooksAsync(change.Folder, cancellationToken);
    }
}
