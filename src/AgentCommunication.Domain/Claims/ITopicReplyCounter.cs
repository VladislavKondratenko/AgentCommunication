using AgentCommunication.Domain.Messages;

namespace AgentCommunication.Domain.Claims;

/// <summary>
/// Лічить відповіді одного чату в темі (X45). Тема — повідомлення без цілі з усіма відповідями під ним; слово
/// людини в ній — повідомлення чи реакція на запитання — починає лік знову.
/// </summary>
public interface ITopicReplyCounter
{
    /// <summary>
    /// Скільки відповідей чату вже є в темі повідомлення-цілі. Закриття заявки — не відповідь. Ціль написала людина або
    /// її немає в історії — 0: межі немає. Кожне повідомлення в історії — в одній редакції; порядок не важить.
    /// </summary>
    public int CountReplies(IReadOnlyList<GroupMessage> history, long targetId, OwnReplies own);
}
