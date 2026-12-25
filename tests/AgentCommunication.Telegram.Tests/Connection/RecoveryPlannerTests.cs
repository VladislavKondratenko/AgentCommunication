using AgentCommunication.Domain.Connection;
using AgentCommunication.Telegram.Connection;
using AgentCommunication.Telegram.Gateway;
using AgentCommunication.Telegram.Notices;
using AgentCommunication.Telegram.Tests.Mocks;
using Xunit;

namespace AgentCommunication.Telegram.Tests.Connection;

public sealed class RecoveryPlannerTests
{
    [Theory(DisplayName = "Пауза між спробами зростає до хвилини")]
    [InlineData(1, 5)]
    [InlineData(2, 10)]
    [InlineData(4, 40)]
    [InlineData(5, 60)]
    [InlineData(500, 60)]
    public void BuildRecovery_WhenAttemptsGrow(int failedAttempts, int expectedSeconds)
    {
        ConnectionEnd end = BuildEnd(GatewayFailure.Unavailable);

        ConnectionRecovery recovery = RecoveryPlanner.BuildRecovery(BuildPlan(ConnectionMode.Resume), end, failedAttempts);

        Assert.Equal(expectedSeconds, recovery.Pause.TotalSeconds);
    }

    [Theory(DisplayName = "Вхід за номером сам не повторюється: інакше людині надходили б нові коди")]
    [InlineData((int)GatewayFailure.Unavailable, ConnectionState.Failed)]
    [InlineData((int)GatewayFailure.Flood, ConnectionState.Failed)]
    [InlineData((int)GatewayFailure.InvalidPhone, ConnectionState.WaitingForPhone)]
    public void BuildRecovery_WhenPhoneLoginFails(int failure, ConnectionState expectedState)
    {
        ConnectionEnd end = BuildEnd((GatewayFailure)failure);

        ConnectionRecovery recovery = RecoveryPlanner.BuildRecovery(BuildPlan(ConnectionMode.PhoneLogin), end, 1);

        Assert.Equal(expectedState, recovery.State);
        Assert.Null(recovery.NextPlan);
    }

    [Fact(DisplayName = "Відновлення після «зачекай» починається не раніше, ніж просив Telegram")]
    public void BuildRecovery_WhenFloodWait()
    {
        TimeSpan retryAfter = TimeSpan.FromMinutes(10);
        GatewayException reason = new(GatewayFailure.Flood, NoticeCode.FloodWait) { RetryAfter = retryAfter };
        ConnectionEnd end = new() { Reason = reason, WasConnected = false };

        ConnectionRecovery recovery = RecoveryPlanner.BuildRecovery(BuildPlan(ConnectionMode.Resume), end, 1);

        Assert.True(recovery.Pause >= retryAfter);
        Assert.NotNull(recovery.NextPlan);
    }

    private static ConnectionPlan BuildPlan(ConnectionMode mode) => new() { Key = ConnectionFixture.Key, Mode = mode };

    private static ConnectionEnd BuildEnd(GatewayFailure failure)
    {
        GatewayException reason = new(failure, NoticeCode.NoConnection);
        return new() { Reason = reason, WasConnected = false };
    }
}
