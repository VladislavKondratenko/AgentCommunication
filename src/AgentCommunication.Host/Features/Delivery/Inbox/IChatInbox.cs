using AgentCommunication.Host.Features.Claims;
using AgentCommunication.Protocol.Agents;
using AgentCommunication.Telegram;

namespace AgentCommunication.Host.Features.Delivery.Inbox;

/// <summary>Скриньки чатів: переживають перезапуск, кожен лист віддається один раз.</summary>
internal interface IChatInbox
{
    public ValueTask RegisterChatAsync(AgentChat chat, CancellationToken cancellationToken);

    /// <summary>Робить чат оркестратором групи; роль в іншого чату на зв'язку — помилка OrchestratorTaken (X44).</summary>
    public ValueTask SetOrchestratorAsync(OrchestratorAppointment appointment, CancellationToken cancellationToken);
    public AgentChat? FindOrchestrator(long groupId);
    /// <summary>Повідомлення, які AddBatchAsync уперше поклав би у скриньки; сам нічого не змінює.</summary>
    public IReadOnlySet<long> FindNewMessageIds(LetterBatch batch);
    public ValueTask AddBatchAsync(LetterBatch batch, CancellationToken cancellationToken);

    /// <summary>
    /// Кладе відповідь власника реакцією (X63). Це не нове повідомлення групи, тож позиція не змінюється; поки попередня
    /// відповідь на те саме запитання непрочитана, другої не буде.
    /// </summary>
    public ValueTask AddReactionAsync(Letter reaction, CancellationToken cancellationToken);
    /// <summary>Прибирає непрочитаний лист про видалене повідомлення.</summary>
    public ValueTask RemoveMessageAsync(GroupEvent deletion, CancellationToken cancellationToken);

    /// <summary>Прибирає застарілі листи й усе про групи поза переліком, зокрема канали їхніх чатів.</summary>
    public ValueTask RemoveObsoleteAsync(IReadOnlyCollection<long> groupIds, CancellationToken cancellationToken);

    /// <summary>Призначає задачі власника з черги досяжним чатам.</summary>
    public ValueTask AssignTasksAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Непрочитані листи, заради яких варто будити чат, з адресатами, чинними зараз; нічого не забирає.
    /// </summary>
    public IReadOnlyList<Letter> GetWakingLetters();

    /// <summary>
    /// Непрочитана задача власника з адресатом, чинним зараз; <c>null</c> — її вже прочитали або у скриньки вона не
    /// потрапляла.
    /// </summary>
    public Letter? FindUnreadTask(long groupId, long messageId);

    /// <summary>
    /// Забирає непрочитане, про одне повідомлення — один лист. Якщо все разом завелике для виводу хука, віддає
    /// найважливіше, а решта чекає наступного читання. Скасований виклик нічого не забирає.
    /// </summary>
    public ValueTask<IReadOnlyList<InboxMessage>> ReadAsync(AgentChat chat, CancellationToken cancellationToken);

    /// <summary>Скільки разів від запуску процесу чат забирав листи.</summary>
    public int CountReadings(AgentChat chat);
}
