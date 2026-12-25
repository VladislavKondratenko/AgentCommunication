using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Claims;
using AgentCommunication.Host.Features.Delivery.Inbox;
using AgentCommunication.Host.Features.Delivery.Wake;
using AgentCommunication.Protocol.Agents;
using Microsoft.Extensions.Time.Testing;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Delivery.Wake;

public sealed class SignalScheduleTests
{
    private const long GroupId = -100;

    private static readonly TimeSpan ReminderPause = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan ConversationPause = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan Moment = TimeSpan.FromSeconds(1);

    private readonly FakeTimeProvider _time = new();
    private readonly SignalSchedule _schedule;

    public SignalScheduleTests()
    {
        _schedule = new(_time);
    }

    [Fact(DisplayName = "Поки сигнал без відповіді, новий лист чекає 5 хвилин, а тоді йде разом зі старим")]
    public void FindDueSignal_WhenNewLetterArrives()
    {
        long[] expected = [1, 2];
        ChatMail mail = BuildMail(InboxMessageKind.Task, 1, 2);
        SendDue(BuildMail(InboxMessageKind.Task, 1));
        _time.Advance(ReminderPause - Moment);

        WakeSignal? early = _schedule.FindDueSignal(mail);
        _time.Advance(Moment);
        WakeSignal? due = _schedule.FindDueSignal(mail);

        Assert.Null(early);
        Assert.NotNull(due);
        Assert.Equal(expected, due.MessageIds);
    }

    [Fact(DisplayName = "Про той самий набір листів — одне нагадування з іншим номером, далі тиша")]
    public void FindDueSignal_WhenLettersStayUnread()
    {
        ChatMail mail = BuildMail(InboxMessageKind.Task, 1, 2);
        ChatMail smallerMail = BuildMail(InboxMessageKind.Task, 1);
        WakeSignal? first = SendDue(mail);
        _time.Advance(ReminderPause);
        WakeSignal? reminder = SendDue(mail);
        _time.Advance(TimeSpan.FromDays(1));

        WakeSignal? extra = _schedule.FindDueSignal(mail);
        WakeSignal? smaller = _schedule.FindDueSignal(smallerMail);

        Assert.NotEqual(first?.RepeatNumber, reminder?.RepeatNumber);
        Assert.Null(extra);
        Assert.Null(smaller);
    }

    [Theory(DisplayName = "Після читання: розмова людей чекає хвилину від попереднього сигналу, решта — ні")]
    [InlineData((int)InboxMessageKind.PersonMessage, false)]
    [InlineData((int)InboxMessageKind.Task, true)]
    [InlineData((int)InboxMessageKind.ReplyToClaim, true)]
    [InlineData((int)InboxMessageKind.OverlappingClaim, true)]
    public void FindDueSignal_WhenPreviousIsRead(int kind, bool isImmediate)
    {
        ChatMail mail = BuildMail((InboxMessageKind)kind, 2) with { ReadingCount = 1 };
        SendDue(BuildMail(InboxMessageKind.PersonMessage, 1));
        _time.Advance(ConversationPause - Moment);

        WakeSignal? early = _schedule.FindDueSignal(mail);
        _time.Advance(Moment);
        WakeSignal? due = _schedule.FindDueSignal(mail);

        bool isEarly = early is not null;
        Assert.Equal(isImmediate, isEarly);
        Assert.NotNull(due);
    }

    [Fact(DisplayName = "Лишок після порції — сигнал одразу, навіть про ті самі листи, але з іншим номером")]
    public void FindDueSignal_WhenPortionIsRead()
    {
        ChatMail mail = BuildMail(InboxMessageKind.Task, 1);
        ChatMail readOnce = mail with { ReadingCount = 1 };
        ChatMail readTwice = mail with { ReadingCount = 2 };
        WakeSignal? first = SendDue(mail);

        WakeSignal? second = SendDue(readOnce);
        WakeSignal? third = SendDue(readTwice);

        int?[] numbers = [first?.RepeatNumber, second?.RepeatNumber, third?.RepeatNumber];
        Assert.Equal([0, 1, 2], numbers);
    }

    [Fact(DisplayName = "Після /clear та сама адреса: про ті самі листи новій сесії — текст з іншим номером")]
    public void FindDueSignal_WhenSessionIsCleared()
    {
        ChatMail mail = BuildMail(InboxMessageKind.Task, 1);
        AgentChat cleared = mail.Chat.Chat with { SessionId = "cleared" };
        ReachableChat clearedChat = mail.Chat with { Chat = cleared };
        ChatMail clearedMail = mail with { Chat = clearedChat };
        SendDue(mail);

        WakeSignal? signal = _schedule.FindDueSignal(clearedMail);

        Assert.Equal(1, signal?.RepeatNumber);
    }

    [Fact(DisplayName = "Закритий чат забувається лише згодом: канал, що повернувся одразу, не отримує того самого сигналу")]
    public void RemoveClosedChats_KeepsRecent()
    {
        ChatMail mail = BuildMail(InboxMessageKind.Task, 1);
        SendDue(mail);
        _time.Advance(Moment);
        _schedule.RemoveClosedChats([]);
        WakeSignal? recent = _schedule.FindDueSignal(mail);
        _time.Advance(ReminderPause);

        _schedule.RemoveClosedChats([]);
        WakeSignal? forgotten = _schedule.FindDueSignal(mail);

        Assert.Null(recent);
        Assert.Equal(0, forgotten?.RepeatNumber);
    }

    private static ChatMail BuildMail(InboxMessageKind kind, params long[] messageIds)
    {
        AgentChat chat = new() { SessionId = "chat", GroupId = GroupId };
        SessionLink link = new() { Address = "address", Token = "token" };
        ReachableChat recipient = new() { Chat = chat, Link = link, LastSeenAt = DateTimeOffset.UnixEpoch };
        return new()
        {
            Chat = recipient,
            Letters = [.. messageIds.Select(x => BuildLetter(kind, x))],
            ReadingCount = 0,
        };
    }

    private static Letter BuildLetter(InboxMessageKind kind, long messageId)
    {
        GroupMessage message = new()
        {
            GroupId = GroupId,
            Id = messageId,
            AuthorId = 1,
            AuthorName = "Owner",
            Text = "text",
            SentAt = DateTimeOffset.UnixEpoch,
        };
        InboxMessage content = new() { Kind = kind, Message = message, IsFromOwner = true };
        return new() { GroupId = GroupId, Content = content };
    }

    private WakeSignal? SendDue(ChatMail mail)
    {
        WakeSignal? signal = _schedule.FindDueSignal(mail);
        if (signal is not null)
        {
            _schedule.AddSent(signal);
        }

        return signal;
    }
}
