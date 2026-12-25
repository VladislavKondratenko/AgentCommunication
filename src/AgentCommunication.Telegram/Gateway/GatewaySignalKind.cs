namespace AgentCommunication.Telegram.Gateway;

/// <summary>Про що повідомив Telegram.</summary>
internal enum GatewaySignalKind
{
    None = 0,
    Changed = 1,
    GroupOutdated = 2,
    AllOutdated = 3,
}
