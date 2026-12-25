using AgentCommunication.Domain.Connection;

namespace AgentCommunication.Telegram.Connection;

/// <summary>Що робити після втрати з'єднання. Без наступного плану цикл чекає на людину.</summary>
internal sealed record class ConnectionRecovery
{
    public required ConnectionState State { get; init; }
    public ConnectionPlan? NextPlan { get; init; }
    public TimeSpan Pause { get; init; }
}
