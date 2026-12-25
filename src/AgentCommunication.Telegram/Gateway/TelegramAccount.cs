namespace AgentCommunication.Telegram.Gateway;

/// <summary>Акаунт, що увійшов; номера телефону тут немає навмисно (A15).</summary>
internal sealed record class TelegramAccount
{
    public required long UserId { get; init; }
    public required string Name { get; init; }
}
