namespace AgentCommunication.Host.Features.Projects.Hooks;

/// <summary>
/// Хуки Claude Code (X28) і скіл із правилами спілкування (X32) в корені репозиторію: змінюються разом. Відмова —
/// DomainException, файли лишаються як були.
/// </summary>
internal interface IHookInstaller
{
    /// <summary>Лише про хуки: відсутній скіл доставляє UpdateAsync.</summary>
    public ValueTask<bool> HasHooksAsync(string root, CancellationToken cancellationToken);
    public ValueTask AddHooksAsync(string root, CancellationToken cancellationToken);
    public ValueTask RemoveHooksAsync(string root, CancellationToken cancellationToken);

    /// <summary>
    /// Повертає щойно прибране. Хуки стають, навіть коли скіл ставити не можна: вони могли стояти й без нього.
    /// </summary>
    public ValueTask RestoreHooksAsync(string root, CancellationToken cancellationToken);

    /// <summary>
    /// Приводить хуки й скіл до поточної версії утиліти. Записів утиліти немає — хуки вимкнено, нічого не робить.
    /// </summary>
    public ValueTask UpdateAsync(string root, CancellationToken cancellationToken);
}
