namespace AgentCommunication.Host.Tests.Features.Claims.Mocks;

/// <summary>Час стоїть, доки його не зсунуть; пауза минає одразу, але годинник зсувається на її тривалість. Межа часу дії не спливає.</summary>
internal sealed class SandboxTimeProvider : TimeProvider
{
    private readonly Lock _lock = new();

    private DateTimeOffset _now;

    public SandboxTimeProvider(DateTimeOffset start)
    {
        _now = start;
    }

    public override DateTimeOffset GetUtcNow()
    {
        lock (_lock)
        {
            return _now;
        }
    }

    public void Advance(TimeSpan duration)
    {
        lock (_lock)
        {
            _now += duration;
        }
    }

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        // Таймер скасування — не пауза, а межа: спливши одразу, вона обірвала б кожну обмежену дію.
        if (state is CancellationTokenSource)
        {
            return base.CreateTimer(callback, state, dueTime, period);
        }

        Advance(dueTime);
        return base.CreateTimer(callback, state, TimeSpan.Zero, period);
    }
}
