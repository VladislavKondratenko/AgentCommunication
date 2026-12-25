namespace AgentCommunication.Telegram;

/// <summary>Налаштування межі з Telegram.</summary>
public sealed class TelegramOptions
{
    /// <summary>Тека даних утиліти поза репозиторієм (X25): тут лежать зашифровані ключ і сесія.</summary>
    public string DataFolder { get; set; } = string.Empty;
}
