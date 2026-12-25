namespace AgentCommunication.Host.Features.Projects.Hooks;

/// <summary>Хуки Claude Code в корені репозиторію (X28); відмова — DomainException, файл лишається як був.</summary>
internal interface IHookInstaller
{
    public ValueTask<bool> HasHooksAsync(string root, CancellationToken cancellationToken);
    public ValueTask AddHooksAsync(string root, CancellationToken cancellationToken);
    public ValueTask RemoveHooksAsync(string root, CancellationToken cancellationToken);
}
