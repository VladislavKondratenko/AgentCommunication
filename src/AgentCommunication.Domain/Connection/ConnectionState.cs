namespace AgentCommunication.Domain.Connection;

/// <summary>Стан з'єднання з Telegram.</summary>
public enum ConnectionState
{
    Unknown = 0,
    NoKey = 1,
    Connecting = 2,
    WaitingForQrScan = 3,
    WaitingForPhone = 4,
    WaitingForCode = 5,
    WaitingForPassword = 6,
    Connected = 7,
    Failed = 8,
}
