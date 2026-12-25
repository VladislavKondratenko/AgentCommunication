using CommunityToolkit.Mvvm.ComponentModel;

namespace AgentCommunication.Desktop.Features.Shared.Hosting;

/// <summary>
/// Значення, яке людина змінює на екрані, а зберігає фоновий процес. Екран показує вибір одразу; якщо зберегти не
/// вдалося, повертається значення процесу.
/// </summary>
internal sealed class HostSetting<T> : ObservableObject
    where T : struct
{
    private readonly Func<T, CancellationToken, ValueTask<bool>> _save;
    private readonly EqualityComparer<T> _comparer = EqualityComparer<T>.Default;

    private T _value;
    private T _confirmedValue;

    public HostSetting(T value, Func<T, CancellationToken, ValueTask<bool>> save)
    {
        _value = value;
        _confirmedValue = value;
        _save = save;
        SaveCommand = new(SaveAsync);
    }

    public AsyncCommand SaveCommand { get; }

    public T Value
    {
        get => _value;
        set
        {
            if (SetProperty(ref _value, value))
            {
                SaveCommand.Execute(null);
            }
        }
    }

    public void Apply(T confirmedValue)
    {
        _confirmedValue = confirmedValue;

        // Під час збереження опитування ще може принести старе значення: воно не має перебити вибір людини.
        if (SaveCommand.IsRunning is false)
        {
            ResetToConfirmed();
        }
    }

    private async ValueTask SaveAsync(CancellationToken cancellationToken)
    {
        bool isSaved;
        T savedValue;

        // Поки зберігалося одне значення, людина могла вибрати інше (кілька натискань «більше» поспіль).
        do
        {
            savedValue = _value;
            isSaved = await _save(savedValue, cancellationToken);
        }
        while (isSaved && _comparer.Equals(savedValue, _value) is false);

        ResetToConfirmed();
    }

    private void ResetToConfirmed() => SetProperty(ref _value, _confirmedValue, nameof(Value));
}
