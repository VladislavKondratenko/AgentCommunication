using NSubstitute;

namespace AgentCommunication.Cli.Tests.Mocks;

/// <summary>Годинник, у якому кожен відлік закінчується одразу: тайм-аут без справжнього очікування.</summary>
internal sealed class ExpiredTimeProvider : TimeProvider
{
    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        callback(state);

        return Substitute.For<ITimer>();
    }
}
