using AgentCommunication.Domain.Projects;
using AgentCommunication.Host.Features.Claims;
using AgentCommunication.Host.Features.Delivery.Agents;
using AgentCommunication.Host.Features.Delivery.Inbox;
using AgentCommunication.Protocol.Agents;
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

    private static readonly SessionLink Link = new() { Address = "address", Token = "token" };

    private readonly FakeTimeProvider _time = new();
    private readonly ReachableChats _reachableChats;
    private readonly ChatActivity _activity;

    public ChatActivityTests()
    {
        _reachableChats = new(_time);
        _activity = new(_reachableChats, _time);
    }

    [Fact(DisplayName = "Досяжні: чат, що звертався двічі, — один; чужа група й той, хто звернувся без каналу, не рахуються")]
    public void FillChats_CountsReachableChats()
    {
        const int expected = 2;
        AgentChat first = BuildChat("first", GroupId);
        AgentChat second = BuildChat("second", GroupId);
        AgentChat other = BuildChat("other", OtherGroupId);
        AgentChat closed = BuildChat("closed", GroupId);
        AgentChat[] sightings = [first, first, second, other, closed];
        foreach (AgentChat chat in sightings)
        {
            _activity.AddSighting(chat, Link);
        }

        _activity.AddSighting(closed, null);

        ProjectSummary summary = _activity.FillChats(Project);

        Assert.Equal(expected, summary.ReachableChatCount);
    }

    [Fact(DisplayName = "Чат без каналу — нещодавній, а з каналом — досяжний, а не обидва разом")]
    public void FillChats_WhenChatBecomesReachable_CountsItOnce()
    {
        AgentChat chat = BuildChat("first", GroupId);
        _activity.AddSighting(chat, null);
        ProjectSummary working = _activity.FillChats(Project);
        _activity.AddSighting(chat, Link);

        ProjectSummary reachable = _activity.FillChats(Project);

        Assert.Equal((0, 1), (working.ReachableChatCount, working.RecentChatCount));
        Assert.Equal((1, 0), (reachable.ReachableChatCount, reachable.RecentChatCount));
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
        _activity.AddSighting(early, null);
        _time.Advance(pause);
        _activity.AddSighting(late, null);
        _time.Advance(shortPause);
        _activity.AddSighting(other, null);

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
}
