namespace AgentCommunication.Host.Features.Projects.Hooks;

/// <summary>Змінює хуки разом зі збереженням проєкту: або стало і те, і те, або нічого.</summary>
internal interface IHookSwitcher
{
    /// <summary>
    /// Спершу хуки, потім saveAsync: відмова хуків означає, що нічого не збережено. Збій збереження повертає хуки назад.
    /// </summary>
    public ValueTask ApplyAsync(
        HookChange change, Func<CancellationToken, ValueTask> saveAsync, CancellationToken cancellationToken);
}
