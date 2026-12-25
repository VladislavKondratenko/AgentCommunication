using AgentCommunication.Domain.Projects;
using AgentCommunication.Host.Features.Claims;
using AgentCommunication.Host.Features.Delivery.Agents;
using AgentCommunication.Host.Features.Delivery.Inbox;
using Microsoft.Extensions.Time.Testing;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Delivery.Agents;

public sealed class ChatActivityTests
{
    private const long GroupId = 1;
    private const long OtherGroupId = 2;

    private static readonly ProjectSummary Project = new()
    {
        RepositoryName = "owner/Bookstore", Folder = "Bookstore", GroupId = GroupId, GroupTitle = "Bookstore",
        DailyLimit = 50, ExtraToday = 0, SentToday = 0, IsPaused = false,
    };

    private readonly WaitingRoom _waitingRoom = new();
    private readonly FakeTimeProvider _time = new();
    private readonly ChatActivity _activity;

    public ChatActivityTests()
    {
        _activity = new(_waitingRoom, _time);
    }

    [Fact(DisplayName = "Слухачі: чат, що чекає двічі, — один; чужа група й той, хто перестав чекати, не рахуються")]
    public void FillChats_CountsListeners()
    {
        const int expected = 2;
        AddSeat("first", GroupId);
        AddSeat("first", GroupId);
        AddSeat("second", GroupId);
        AddSeat("third", OtherGroupId);
        WaitingSeat finished = AddSeat("fourth", GroupId);
        _waitingRoom.Remove(finished);

        ProjectSummary summary = _activity.FillChats(Project);

        Assert.Equal(expected, summary.ListenerCount);
    }

    [Fact(DisplayName = "Чат працює: він нещодавній, а коли сідає слухати — уже слухач, а не обидва разом")]
    public void FillChats_WhenChatStartsListening_CountsItOnce()
    {
        const string sessionId = "first";
        AgentChat chat = BuildChat(sessionId, GroupId);
        _activity.AddSighting(chat);
        ProjectSummary working = _activity.FillChats(Project);
        AddSeat(sessionId, GroupId);

        ProjectSummary listening = _activity.FillChats(Project);

        Assert.Equal((0, 1), (working.ListenerCount, working.RecentChatCount));
        Assert.Equal((1, 0), (listening.ListenerCount, listening.RecentChatCount));
    }

    [Fact(DisplayName = "Час — від останнього з чатів цієї групи; за чверть години чат забувається")]
    public void FillChats_ShowsTimeOfLatestChat()
    {
        const int pauseMinutes = 10;
        const int expectedMinutes = 3;
        TimeSpan pause = TimeSpan.FromMinutes(pauseMinutes);
        TimeSpan shortPause = TimeSpan.FromMinutes(expectedMinutes);
        AgentChat early = BuildChat("early", GroupId);
        AgentChat late = BuildChat("late", GroupId);
        AgentChat other = BuildChat("other", OtherGroupId);
        _activity.AddSighting(early);
        _time.Advance(pause);
        _activity.AddSighting(late);
        _time.Advance(shortPause);
        _activity.AddSighting(other);

        ProjectSummary both = _activity.FillChats(Project);
        _time.Advance(shortPause);
        ProjectSummary latest = _activity.FillChats(Project);
        _time.Advance(pause);
        ProjectSummary none = _activity.FillChats(Project);

        Assert.Equal((2, expectedMinutes), (both.RecentChatCount, both.MinutesSinceRecentChat));
        Assert.Equal(1, latest.RecentChatCount);
        Assert.Equal((0, 0), (none.RecentChatCount, none.MinutesSinceRecentChat));
    }

    private static AgentChat BuildChat(string sessionId, long groupId)
    {
        return new() { SessionId = sessionId, GroupId = groupId };
    }

    private WaitingSeat AddSeat(string sessionId, long groupId)
    {
        AgentChat chat = BuildChat(sessionId, groupId);
        WaitingSeat seat = new() { Chat = chat };
        _waitingRoom.Add(seat);
        return seat;
    }
}
