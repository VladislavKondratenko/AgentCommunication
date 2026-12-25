using NSubstitute;

namespace AgentCommunication.Cli.Tests.Mocks;

/// <summary>Годинник, у якому відлік, не довший за межу, закінчується одразу, а довший — ніколи.</summary>
internal sealed class ShortLimitTimeProvider : TimeProvider
{
    private readonly TimeSpan _limit;

    public ShortLimitTimeProvider(TimeSpan limit)
    {
        _limit = limit;
    }

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        if (dueTime <= _limit)
        {
            callback(state);
        }

        return Substitute.For<ITimer>();
    }
}
