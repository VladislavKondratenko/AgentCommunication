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
    private readonly ILetterRecipientFinder _recipientFinder;
    private readonly IOrchestratorLetterFilter _letterFilter;
    private readonly TimeProvider _timeProvider;

    public DeliveryPlanner(
        IReachableChats reachableChats,
        ILetterRecipientFinder recipientFinder,
        IOrchestratorLetterFilter letterFilter,
        TimeProvider timeProvider)
    {
        _reachableChats = reachableChats;
        _recipientFinder = recipientFinder;
        _letterFilter = letterFilter;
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
        DeliveryState placed = batch.Source.Kind is MessageBatchKind.Edited ? renewed : PlaceNewLetters(renewed, batch);
        DeliveryState merged = AnsweredTaskRule.MergeLetters(placed, batch.Source);
        return _letterFilter.RemoveUnneeded(merged, batch.Source.GroupId);
    }

    public DeliveryState AssignTasks(DeliveryState state)
    {
        IReadOnlyList<Letter> unassigned =
        [
            .. state.Letters
                .Where(x => x.Content.Kind is InboxMessageKind.Task && IsRecipientReachable(x) is false)
                .Where(x => state.FindOrchestrator(x.GroupId) is null && LetterWakeRule.ShouldWake(x, null))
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
                .Where(x => IsRecipient(state, x, chat) || IsUnclaimedTask(state, x))
                .OrderBy(x => x.Content.Message.Id),
        ];
    }

    public IReadOnlyList<Letter> FindWakingLetters(DeliveryState state)
    {
        return
        [
            .. state.Letters
                .Select(x => (Letter: x, RecipientId: _recipientFinder.FindRecipientId(state, x)))
                .Where(x => LetterWakeRule.ShouldWake(x.Letter, x.RecipientId))
                .Select(x => x.Letter with { SessionId = x.RecipientId }),
        ];
    }

    private DeliveryState ReplaceLetters(DeliveryState state, LetterBatch batch)
    {
        IReadOnlyList<Letter> obsolete = [.. state.Letters.Where(x => LetterFreshness.IsObsolete(x, batch.Source))];
        if (obsolete.Count == 0)
        {
            return state;
        }

        DateTimeOffset now = _timeProvider.GetUtcNow();
        IEnumerable<Letter> renewed = batch.Letters
            .Where(x => LetterFreshness.IsRenewal(x, obsolete))
            .Select(x => LetterTranscript.RestoreText(x, obsolete))
            .Select(x => SetRecipient(x, obsolete).MarkAssigned(now));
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
        return previous?.SessionId is string sessionId
            ? letter with { SessionId = sessionId, IsFromQueue = previous.IsFromQueue, AssignedAt = previous.AssignedAt }
            : letter;
    }

    private DeliveryState PlaceNewLetters(DeliveryState state, LetterBatch batch)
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
        DateTimeOffset now = _timeProvider.GetUtcNow();
        IEnumerable<Letter> newLetters = known is null
            ? []
            : batch.Letters
                .Where(x => x.Content.Message.Id > known.LastMessageId)
                .OrderBy(x => x.Content.Message.Id)
                .Select(x => x.MarkAssigned(now));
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
                .Where(x => LetterWakeRule.ShouldWake(x, x.SessionId))
                .Select(x => x.SessionId),
        ];
        IReadOnlyList<ReachableChat> chats = _reachableChats.FindInGroup(task.GroupId);
        string? holderId = AnsweredTaskRule.FindHolderId(state, task);
        ReachableChat? recipient = chats.FirstOrDefault(x => x.Chat.SessionId == holderId)
            ?? chats.FirstOrDefault(x => busyIds.Contains(x.Chat.SessionId) is false);
        if (recipient is null)
        {
            return state;
        }

        Letter assigned = task with
        {
            SessionId = recipient.Chat.SessionId,
            IsFromQueue = true,
            AssignedAt = _timeProvider.GetUtcNow(),
        };
        return state with { Letters = [.. state.Letters.Select(x => x == task ? assigned : x)] };
    }

    private bool IsRecipient(DeliveryState state, Letter letter, AgentChat chat)
    {
        return _recipientFinder.FindRecipientId(state, letter) == chat.SessionId;
    }

    // Задачі групи з оркестратором чекають на нього, хоч би скільки його не було (X44).
    private bool IsUnclaimedTask(DeliveryState state, Letter letter)
    {
        if (letter.Content.Kind is not InboxMessageKind.Task || state.FindOrchestrator(letter.GroupId) is not null)
        {
            return false;
        }

        DateTimeOffset assignedAt = letter.AssignedAt ?? letter.Content.Message.SentAt;
        TimeSpan holding = _timeProvider.GetUtcNow() - assignedAt;
        return holding > TaskHoldPeriod || IsRecipientReachable(letter) is false;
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
