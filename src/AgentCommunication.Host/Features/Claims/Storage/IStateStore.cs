namespace AgentCommunication.Host.Features.Claims.Storage;

/// <summary>
/// Стан у пам'яті з атомарним записом на диск. Зміни виконуються по черзі; якщо зміна повернула той самий об'єкт,
/// файл не переписується.
/// </summary>
internal interface IStateStore<TState>
    where TState : class, IStoredState, new()
{
    public TState GetState();

    /// <summary>Скасування діє лише до початку зміни: розпочатий запис доводиться до кінця.</summary>
    public ValueTask UpdateAsync(Func<TState, TState> change, CancellationToken cancellationToken);
}
