namespace AgentCommunication.Host.Tests.Features.Claims.Mocks;

/// <summary>Паузи між повторами майже миттєві, щоб тест фонового циклу не чекав справжніх секунд.</summary>
internal sealed class HastyTimeProvider : TimeProvider
{
    private static readonly TimeSpan ShortDelay = TimeSpan.FromMilliseconds(10);

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        return base.CreateTimer(callback, state, ShortDelay, period);
    }
}
