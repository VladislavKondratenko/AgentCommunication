using AgentCommunication.Telegram.Gateway;

namespace AgentCommunication.Telegram.Connection;

/// <summary>Чим закінчилася одна спроба з'єднання.</summary>
internal sealed record class ConnectionEnd
{
    public required GatewayException Reason { get; init; }
    public required bool WasConnected { get; init; }
}
