namespace AgentCommunication.Desktop.Features.Shell.Instances;

/// <summary>Одне вікно на користувача й теку даних: другий запуск показує вже відкрите.</summary>
internal interface IWindowInstance
{
    /// <summary>Програму запустили ще раз: наявне вікно має вийти наперед.</summary>
    public event EventHandler? OpenRequested;
    /// <summary>true — цей процес відкриває вікно; false — своє вікно показав той, що вже працює.</summary>
    public ValueTask<bool> TryStartAsync(CancellationToken cancellationToken);
    /// <summary>Приймає звернення наступних запусків, доки програма працює.</summary>
    public ValueTask WatchAsync(CancellationToken cancellationToken);
}
