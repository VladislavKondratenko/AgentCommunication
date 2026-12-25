using AgentCommunication.Domain.Connection;
using AgentCommunication.Telegram.Gateway;

namespace AgentCommunication.Telegram.Connection;

/// <summary>Чисте правило: повторити самому, почати вхід заново чи чекати на людину.</summary>
internal static class RecoveryPlanner
{
    private const int LongestShift = 4;

    private static readonly TimeSpan FirstPause = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan LongestPause = TimeSpan.FromSeconds(60);

    public static ConnectionRecovery BuildRecovery(ConnectionPlan plan, ConnectionEnd end, int failedAttempts)
    {
        ConnectionMode mode = end.WasConnected ? ConnectionMode.Resume : plan.Mode;
        ConnectionPlan samePlan = plan with { Mode = mode, Phone = null };
        TimeSpan pause = ComputePause(failedAttempts);

        return (end.Reason.Failure, mode) switch
        {
            (GatewayFailure.Unavailable, ConnectionMode.Resume or ConnectionMode.QrLogin) =>
                new() { State = ConnectionState.Failed, NextPlan = samePlan, Pause = pause },
            (GatewayFailure.Flood, ConnectionMode.Resume) =>
                new() { State = ConnectionState.Failed, NextPlan = samePlan, Pause = end.Reason.RetryAfter + pause },
            (GatewayFailure.Revoked, ConnectionMode.Resume) =>
                new() { State = ConnectionState.Connecting, NextPlan = BuildNewLogin(plan, end) },
            (GatewayFailure.InvalidPhone, _) => new() { State = ConnectionState.WaitingForPhone },
            // Код із телефону одноразовий: повторна спроба сама надіслала б людині ще один.
            _ => new() { State = ConnectionState.Failed },
        };
    }

    private static ConnectionPlan BuildNewLogin(ConnectionPlan plan, ConnectionEnd end) =>
        new() { Key = plan.Key, Mode = ConnectionMode.QrLogin, Notice = end.Reason.Notice };

    private static TimeSpan ComputePause(int failedAttempts)
    {
        int shift = Math.Clamp(failedAttempts - 1, 0, LongestShift);
        TimeSpan pause = FirstPause * (1 << shift);
        return pause < LongestPause ? pause : LongestPause;
    }
}
