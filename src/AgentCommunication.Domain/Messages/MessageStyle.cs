namespace AgentCommunication.Domain.Messages;

/// <summary>Вигляд частини повідомлення в групі (X40).</summary>
public enum MessageStyle
{
    None = 0,
    Bold = 1,

    /// <summary>Цитата, яку Telegram згортає, коли вона довга.</summary>
    Quote = 2,
    Italic = 3,
}
