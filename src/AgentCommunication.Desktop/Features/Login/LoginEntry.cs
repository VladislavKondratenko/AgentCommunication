namespace AgentCommunication.Desktop.Features.Login;

/// <summary>Який екран входу людина відкрила сама, а не за станом з'єднання.</summary>
internal enum LoginEntry
{
    None = 0,
    NewLogin = 1,
    Phone = 2,
    ApiKey = 3,
}
