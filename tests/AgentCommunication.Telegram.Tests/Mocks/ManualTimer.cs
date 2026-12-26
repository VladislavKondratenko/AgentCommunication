namespace AgentCommunication.Telegram.Tests.Mocks;

/// <summary>Одноразовий таймер <see cref="ManualTimeProvider"/>.</summary>
internal sealed class ManualTimer : ITimer
{
    private readonly ManualTimeProvider _time;
    private readonly Action _callback;

    public ManualTimer(ManualTimeProvider time, Action callback)
    {
        _time = time;
        _callback = callback;
    }

    /// <summary>Null — таймер зупинено.</summary>
    public TimeSpan? DueAt { get; private set; }

    bool ITimer.Change(TimeSpan dueTime, TimeSpan period)
    {
        DueAt = dueTime == Timeout.InfiniteTimeSpan ? null : _time.Elapsed + dueTime;
        return true;
    }

    public void RunCallback()
    {
        DueAt = null;
        _callback();
    }

    public void Dispose()
    {
        DueAt = null;
    }

    public ValueTask DisposeAsync()
    {
        Dispose();
        return ValueTask.CompletedTask;
    }
}
