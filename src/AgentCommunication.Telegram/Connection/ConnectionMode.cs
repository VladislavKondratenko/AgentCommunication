namespace AgentCommunication.Telegram.Connection;

/// <summary>Як з'єднання стає робочим.</summary>
internal enum ConnectionMode
{
    None = 0,
    Resume = 1,
    QrLogin = 2,
    PhoneLogin = 3,
}
