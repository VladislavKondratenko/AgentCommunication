using AgentCommunication.Host.Features.Claims;
using AgentCommunication.Host.Features.Claims.History;
using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Host.Features.Delivery.Inbox;

internal sealed class DeliveryPlanner : IDeliveryPlanner
{
    // Точніше не треба, а запис на диск із кожним викликом хука сповільнив би агента.
    private static readonly TimeSpan PresencePrecision = TimeSpan.FromMinutes(5);

    private readonly IWaitingRoom _waitingRoom;
    private readonly TimeProvider _timeProvider;

    public DeliveryPlanner(IWaitingRoom waitingRoom, TimeProvider timeProvider)
    {
        _waitingRoom = waitingRoom;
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

    private DeliveryState ReplaceLetters(DeliveryState state, LetterBatch batch)
    {
        IReadOnlyList<Letter> obsolete = [.. state.Letters.Where(x => LetterFreshness.IsObsolete(x, batch.Source))];
        if (obsolete.Count == 0)
        {
            return state;
        }

        IEnumerable<Letter> renewed = batch.Letters.Where(x => LetterFreshness.IsRenewal(x, obsolete));
        DeliveryState cleaned = state with { Letters = [.. state.Letters.Except(obsolete)] };
        return renewed.Aggregate(cleaned, PlaceLetter);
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
        IEnumerable<Letter> newLetters = known is null
            ? []
            : batch.Letters.Where(x => x.Content.Message.Id > known.LastMessageId).OrderBy(x => x.Content.Message.Id);
        HandledPosition position = new() { GroupId = groupId, LastMessageId = lastMessageId };
        DeliveryState moved = state with
        {
            Positions = [.. state.Positions.Where(x => x.GroupId != groupId), position],
        };
        return newLetters.Aggregate(moved, PlaceLetter);
    }

    private DeliveryState PlaceLetter(DeliveryState state, Letter letter)
    {
        Letter addressed = letter.Content.Kind is InboxMessageKind.Task
            ? letter with { SessionId = FindTaskRecipient(state, letter) }
            : letter;
        return state with { Letters = [.. state.Letters, addressed] };
    }

    // Чат, що звертався нещодавно, але не чекає, міг уже закритися: задача на нього застрягла б, тож іде в чергу.
    private string? FindTaskRecipient(DeliveryState state, Letter task)
    {
        if (IsRecipientWaiting(task))
        {
            return task.SessionId;
        }

        ChatPresence? recipient = state.Chats
            .Where(x => x.Chat.GroupId == task.GroupId && IsReadyForTask(state, x.Chat))
            .OrderByDescending(x => x.LastSeenAt)
            .ThenBy(x => x.Chat.SessionId, StringComparer.Ordinal)
            .FirstOrDefault();
        return recipient?.Chat.SessionId;
    }

    // Чат, який уже отримав задачу, прокидається й більше не чекає: наступна має дістатися іншому.
    private bool IsReadyForTask(DeliveryState state, AgentChat chat)
    {
        bool hasTask = state.Letters.Any(
            x => x.GroupId == chat.GroupId && x.SessionId == chat.SessionId && x.Content.Kind is InboxMessageKind.Task);
        return _waitingRoom.IsWaiting(chat) && hasTask is false;
    }

    private bool IsUnclaimedTask(Letter letter)
    {
        return letter.Content.Kind is InboxMessageKind.Task && IsRecipientWaiting(letter) is false;
    }

    private bool IsRecipientWaiting(Letter letter)
    {
        if (letter.SessionId is not string sessionId)
        {
            return false;
        }

        AgentChat recipient = new() { SessionId = sessionId, GroupId = letter.GroupId };
        return _waitingRoom.IsWaiting(recipient);
    }
}
