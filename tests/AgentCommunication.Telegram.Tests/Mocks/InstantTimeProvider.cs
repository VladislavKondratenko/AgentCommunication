namespace AgentCommunication.Telegram.Tests.Mocks;

/// <summary>Паузи минають одразу, але їхня тривалість записується.</summary>
internal sealed class InstantTimeProvider : TimeProvider
{
    private readonly Lock _pausesLock = new();
    private readonly List<TimeSpan> _pauses = [];

    public IReadOnlyList<TimeSpan> Pauses
    {
        get
        {
            lock (_pausesLock)
            {
                return [.. _pauses];
            }
        }
    }

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        lock (_pausesLock)
        {
            _pauses.Add(dueTime);
        }

        return base.CreateTimer(callback, state, TimeSpan.Zero, Timeout.InfiniteTimeSpan);
    }
}
