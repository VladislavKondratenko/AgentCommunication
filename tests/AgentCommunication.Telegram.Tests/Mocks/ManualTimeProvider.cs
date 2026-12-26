namespace AgentCommunication.Telegram.Tests.Mocks;

/// <summary>Час стоїть, доки тест сам його не просуне.</summary>
internal sealed class ManualTimeProvider : TimeProvider
{
    private readonly Lock _timersLock = new();
    private readonly List<ManualTimer> _timers = [];
    private TimeSpan _elapsed;

    public TimeSpan Elapsed
    {
        get
        {
            lock (_timersLock)
            {
                return _elapsed;
            }
        }
    }

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        ManualTimer timer = new(this, () => callback(state));
        ITimer schedule = timer;
        schedule.Change(dueTime, period);
        lock (_timersLock)
        {
            _timers.Add(timer);
        }

        return timer;
    }

    public void Advance(TimeSpan step)
    {
        List<ManualTimer> due;
        lock (_timersLock)
        {
            _elapsed += step;
            due = [.. _timers.Where(x => x.DueAt <= _elapsed)];
        }

        foreach (ManualTimer timer in due)
        {
            timer.RunCallback();
        }
    }
}
