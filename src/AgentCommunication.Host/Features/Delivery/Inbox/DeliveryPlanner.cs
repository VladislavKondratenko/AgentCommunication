using AgentCommunication.Host.Features.Claims;
using AgentCommunication.Host.Features.Claims.History;
using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Host.Features.Delivery.Inbox;

internal sealed class DeliveryPlanner : IDeliveryPlanner
{
    // Точніше не треба, а запис на диск із кожним викликом хука сповільнив би агента.
    private static readonly TimeSpan PresencePrecision = TimeSpan.FromMinutes(5);

    // Чат міг відхилити чи відкласти сигнал: далі задачу може взяти будь-хто, щоб вона не застрягла (X43).
    private static readonly TimeSpan TaskHoldPeriod = TimeSpan.FromMinutes(10);

    private readonly IReachableChats _reachableChats;
    private readonly TimeProvider _timeProvider;

    public DeliveryPlanner(IReachableChats reachableChats, TimeProvider timeProvider)
    {
        _reachableChats = reachableChats;
        _timeProvider = timeProvider;
    }

    public DeliveryState RegisterChat(DeliveryState state, AgentChat chat)
    {
        DateTimeOffset now = _timeProvider.GetUtcNow();
        ChatPresence? known = state.Chats.FirstOrDefault(x => x.Chat == chat);
        if (known is not null && now - known.LastSeenAt < PresencePrecision)
        {
            return state;
        }

        DateTimeOffset oldest = now - HistoryWindow.Length;
        ChatPresence current = new() { Chat = chat, LastSeenAt = now };
        return state with
        {
            Chats = [.. state.Chats.Where(x => x.Chat != chat && x.LastSeenAt >= oldest), current],
        };
    }

    public DeliveryState PlaceBatch(DeliveryState state, LetterBatch batch)
    {
        DeliveryState renewed = ReplaceLetters(state, batch);
        return batch.Source.Kind is MessageBatchKind.Edited ? renewed : PlaceNewLetters(renewed, batch);
    }

    public DeliveryState AssignTasks(DeliveryState state)
    {
        IReadOnlyList<Letter> unassigned =
        [
            .. state.Letters
                .Where(x => x.Content.Kind is InboxMessageKind.Task && IsRecipientReachable(x) is false)
                .OrderBy(x => x.GroupId)
                .ThenBy(x => x.Content.Message.Id),
        ];
        return unassigned.Aggregate(state, AssignTask);
    }

    public IReadOnlyList<Letter> FindLetters(DeliveryState state, AgentChat chat)
    {
        return
        [
            .. state.Letters
                .Where(x => x.GroupId == chat.GroupId)
                .Where(x => x.SessionId == chat.SessionId || IsUnclaimedTask(x))
                .OrderBy(x => x.Content.Message.Id),
        ];
    }

    private static DeliveryState ReplaceLetters(DeliveryState state, LetterBatch batch)
    {
        IReadOnlyList<Letter> obsolete = [.. state.Letters.Where(x => LetterFreshness.IsObsolete(x, batch.Source))];
        if (obsolete.Count == 0)
        {
            return state;
        }

        IEnumerable<Letter> renewed = batch.Letters
            .Where(x => LetterFreshness.IsRenewal(x, obsolete))
            .Select(x => SetRecipient(x, obsolete));
        return state with { Letters = [.. state.Letters.Except(obsolete), .. renewed] };
    }

    // Чат уже міг отримати сигнал про задачу: після редагування вона лишається в нього, а не будить іншого.
    private static Letter SetRecipient(Letter letter, IReadOnlyList<Letter> obsolete)
    {
        if (letter.Content.Kind is not InboxMessageKind.Task)
        {
            return letter;
        }

        Letter? previous = obsolete.FirstOrDefault(
            x => x.Content.Kind is InboxMessageKind.Task && x.Content.Message.Id == letter.Content.Message.Id);
        return previous?.SessionId is string sessionId ? letter with { SessionId = sessionId } : letter;
    }

    private static DeliveryState PlaceNewLetters(DeliveryState state, LetterBatch batch)
    {
        const long noMessages = 0;
        long groupId = batch.Source.GroupId;
        long lastMessageId = batch.Source.Messages.Select(x => x.Id).DefaultIfEmpty(noMessages).Max();
        HandledPosition? known = state.Positions.FirstOrDefault(x => x.GroupId == groupId);
        if (known is not null && lastMessageId <= known.LastMessageId)
        {
            return state;
        }

        // Задачі, написані до підключення групи, могли бути давно зроблені.
        IEnumerable<Letter> newLetters = known is null
            ? []
            : batch.Letters.Where(x => x.Content.Message.Id > known.LastMessageId).OrderBy(x => x.Content.Message.Id);
        HandledPosition position = new() { GroupId = groupId, LastMessageId = lastMessageId };
        return state with
        {
            Positions = [.. state.Positions.Where(x => x.GroupId != groupId), position],
            Letters = [.. state.Letters, .. newLetters],
        };
    }

    // Чат із непрочитаною задачею вже має роботу: наступна має дістатися іншому.
    private DeliveryState AssignTask(DeliveryState state, Letter task)
    {
        HashSet<string?> busyIds =
        [
            .. state.Letters
                .Where(x => x.GroupId == task.GroupId && x.Content.Kind is InboxMessageKind.Task)
                .Select(x => x.SessionId),
        ];
        ReachableChat? recipient = _reachableChats.FindInGroup(task.GroupId)
            .FirstOrDefault(x => busyIds.Contains(x.Chat.SessionId) is false);
        if (recipient is null)
        {
            return state;
        }

        Letter assigned = task with { SessionId = recipient.Chat.SessionId };
        return state with { Letters = [.. state.Letters.Select(x => x == task ? assigned : x)] };
    }

    private bool IsUnclaimedTask(Letter letter)
    {
        if (letter.Content.Kind is not InboxMessageKind.Task)
        {
            return false;
        }

        TimeSpan age = _timeProvider.GetUtcNow() - letter.Content.Message.SentAt;
        return age > TaskHoldPeriod || IsRecipientReachable(letter) is false;
    }

    private bool IsRecipientReachable(Letter letter)
    {
        if (letter.SessionId is not string sessionId)
        {
            return false;
        }

        AgentChat recipient = new() { SessionId = sessionId, GroupId = letter.GroupId };
        return _reachableChats.IsReachable(recipient);
    }
}
