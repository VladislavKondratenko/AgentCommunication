using System.Windows.Input;

namespace AgentCommunication.Desktop.Features.Shared.Hosting;

// Не AsyncRelayCommand: той вимикає кнопку на час дії, і фокус клавіатури губиться. Тут повторне натискання
// просто не діє, а кнопка лишається доступною.
internal sealed class AsyncCommand : ICommand
{
    private readonly Func<CancellationToken, ValueTask> _action;
    private readonly Func<bool> _canExecute;

    public AsyncCommand(Func<CancellationToken, ValueTask> action)
        : this(action, () => true)
    {
    }

    public AsyncCommand(Func<CancellationToken, ValueTask> action, Func<bool> canExecute)
    {
        _action = action;
        _canExecute = canExecute;
    }

    public event EventHandler? CanExecuteChanged;

    public bool IsRunning { get; private set; }

    public bool CanExecute(object? parameter) => _canExecute();

    public void Execute(object? parameter)
    {
        RunAsync();

        // async void: неочікуваний виняток має дійти до диспетчера вікна, а не загубитися в Task.
        async void RunAsync() => await ExecuteAsync(CancellationToken.None);
    }

    public async ValueTask ExecuteAsync(CancellationToken cancellationToken)
    {
        if (IsRunning || _canExecute() is false)
        {
            return;
        }

        IsRunning = true;
        try
        {
            await _action(cancellationToken);
        }
        finally
        {
            IsRunning = false;
        }
    }

    public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}
