using AgentCommunication.Host.Features.Claims;
using AgentCommunication.Protocol.Agents;
using AgentCommunication.Telegram;

namespace AgentCommunication.Host.Features.Delivery.Inbox;

/// <summary>Скриньки чатів: переживають перезапуск, кожен лист віддається один раз.</summary>
internal interface IChatInbox
{
    public ValueTask RegisterChatAsync(AgentChat chat, CancellationToken cancellationToken);
    public ValueTask AddBatchAsync(LetterBatch batch, CancellationToken cancellationToken);

    /// <summary>Прибирає непрочитаний лист про видалене повідомлення.</summary>
    public ValueTask RemoveMessageAsync(GroupEvent deletion, CancellationToken cancellationToken);

    /// <summary>Прибирає застарілі листи й усе про групи поза переліком, зокрема канали їхніх чатів.</summary>
    public ValueTask RemoveObsoleteAsync(IReadOnlyCollection<long> groupIds, CancellationToken cancellationToken);

    /// <summary>Призначає задачі з черги досяжним чатам.</summary>
    public ValueTask AssignTasksAsync(CancellationToken cancellationToken);

    /// <summary>Усі непрочитані листи; нічого не забирає.</summary>
    public IReadOnlyList<Letter> GetUnreadLetters();

    /// <summary>Забирає непрочитане. Скасований виклик нічого не забирає.</summary>
    public ValueTask<IReadOnlyList<InboxMessage>> ReadAsync(AgentChat chat, CancellationToken cancellationToken);
}
