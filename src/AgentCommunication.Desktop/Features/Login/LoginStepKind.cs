namespace AgentCommunication.Desktop.Features.Login;

/// <summary>Крок майстра підключення.</summary>
internal enum LoginStepKind
{
    None = 0,
    Connecting = 1,
    ApiKey = 2,
    QrCode = 3,
    Phone = 4,
    Code = 5,
    Password = 6,
    Failed = 7,
}
