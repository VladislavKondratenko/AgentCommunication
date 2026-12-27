namespace AgentCommunication.Domain.Messages;

/// <summary>
/// Кому людина адресувала повідомлення згадкою на його початку (X57). Самих імен тут немає: це чужий текст, а утиліті досить
/// знати, чи йдеться про власника.
/// </summary>
public enum MessageAddressee
{
    /// <summary>Нікого не згадано.</summary>
    None = 0,
    /// <summary>Згадано власника, хоч би й разом з іншими.</summary>
    Owner = 1,
    /// <summary>Згадано лише інших.</summary>
    Other = 2,
}
