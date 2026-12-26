namespace AgentCommunication.Host.Features.Delivery.Inbox;

/// <summary>Одноразове сповіщення, що після кожної зміни починається спочатку.</summary>
internal sealed class ChangeSignal
{
    private readonly Lock _lock = new();

    private TaskCompletionSource _change = BuildChange();

    public Task GetNext()
    {
        lock (_lock)
        {
            return _change.Task;
        }
    }

    public void Publish()
    {
        lock (_lock)
        {
            _change.SetResult();
            _change = BuildChange();
        }
    }

    private static TaskCompletionSource BuildChange()
    {
        // Інакше той, хто чекає на зміну, виконувався б усередині блокування.
        return new(TaskCreationOptions.RunContinuationsAsynchronously);
    }
}
