using AgentCommunication.Host.Features.Claims;
using AgentCommunication.Host.Features.Delivery.Inbox;
using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Host.Features.Delivery.Wake;

internal sealed class SignalSchedule : ISignalSchedule
{
    // Сигнал міг загубитися або чат його відхилив: довше мовчати означало б лишити лист непрочитаним.
    private static readonly TimeSpan ReminderPause = TimeSpan.FromMinutes(5);

    // Жвава розмова людей не має будити чат на кожну репліку.
    private static readonly TimeSpan ConversationPause = TimeSpan.FromMinutes(1);

    private readonly Dictionary<AgentChat, SentWakeSignal> _sent = [];
    private readonly TimeProvider _timeProvider;

    public SignalSchedule(TimeProvider timeProvider)
    {
        _timeProvider = timeProvider;
    }

    public WakeSignal? FindDueSignal(ChatMail mail)
    {
        if (mail.Letters.Count == 0)
        {
            return null;
        }

        WakeSignal signal = BuildSignal(mail);
        SentWakeSignal? previous = _sent.GetValueOrDefault(mail.Chat.Chat);
        // Сигнал у старий канал зник разом із ним.
        if (previous is null || previous.Signal.Recipient.Link != mail.Chat.Link)
        {
            return signal;
        }

        TimeSpan elapsed = _timeProvider.GetUtcNow() - previous.SentAt;
        if (IsUnanswered(previous.Signal, signal))
        {
            return elapsed < ReminderPause ? null : FindReminder(previous.Signal, signal);
        }

        bool isConversation = mail.Letters.All(x => x.Content.Kind is InboxMessageKind.PersonMessage);
        return isConversation && elapsed < ConversationPause ? null : signal;
    }

    public void AddSent(WakeSignal signal)
    {
        _sent[signal.Recipient.Chat] = new() { Signal = signal, SentAt = _timeProvider.GetUtcNow() };
    }

    public void RemoveClosedChats(IReadOnlyList<ReachableChat> openChats)
    {
        // Щойно втрачений канал чат може дати знову: тоді ще треба знати, про що йому вже сигналили.
        DateTimeOffset oldest = _timeProvider.GetUtcNow() - ReminderPause;
        HashSet<AgentChat> openIds = [.. openChats.Select(x => x.Chat)];
        IReadOnlyList<AgentChat> closed =
        [
            .. _sent.Where(x => openIds.Contains(x.Key) is false && x.Value.SentAt < oldest).Select(x => x.Key),
        ];
        foreach (AgentChat chat in closed)
        {
            _sent.Remove(chat);
        }
    }

    // Після читання порціями лишок може бути тим самим, про що вже сигналили, але чат той сигнал уже використав.
    private static bool IsUnanswered(WakeSignal previous, WakeSignal current)
    {
        return previous.ReadingCount == current.ReadingCount
            && previous.MessageIds.Intersect(current.MessageIds).Any();
    }

    // Про той самий набір листів нагадуємо раз: чат, що не прочитав двічі, не прочитає й утретє.
    private static WakeSignal? FindReminder(WakeSignal previous, WakeSignal current)
    {
        bool hasNewMessages = current.MessageIds.Except(previous.MessageIds).Any();
        if (hasNewMessages)
        {
            return current;
        }

        return previous.IsReminder ? null : current with { IsReminder = true };
    }

    private WakeSignal BuildSignal(ChatMail mail)
    {
        IReadOnlyList<long> messageIds = [.. mail.Letters.Select(x => x.Content.Message.Id).Distinct().Order()];
        return new()
        {
            Recipient = mail.Chat,
            MessageIds = messageIds,
            ReadingCount = mail.ReadingCount,
            IsReminder = false,
            RepeatNumber = ComputeRepeatNumber(mail.Chat.Link.Address, messageIds),
        };
    }

    // За адресою, а не за чатом: після /clear той самий процес Claude Code веде вже іншу сесію.
    private int ComputeRepeatNumber(string address, IReadOnlyList<long> messageIds)
    {
        WakeSignal? last = _sent.Values
            .Where(x => x.Signal.Recipient.Link.Address == address)
            .OrderByDescending(x => x.SentAt)
            .ThenByDescending(x => x.Signal.RepeatNumber)
            .FirstOrDefault()?.Signal;
        return last is not null && last.MessageIds.SequenceEqual(messageIds) ? last.RepeatNumber + 1 : 0;
    }
}
