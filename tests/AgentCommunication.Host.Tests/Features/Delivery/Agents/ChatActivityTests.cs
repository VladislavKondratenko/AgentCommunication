using AgentCommunication.Domain.Errors;
using AgentCommunication.Domain.Projects;
using AgentCommunication.Host.Features.Claims;
using AgentCommunication.Host.Features.Delivery.Agents;
using AgentCommunication.Host.Features.Delivery.Inbox;
using AgentCommunication.Host.Tests.Features.Claims.Mocks;
using AgentCommunication.Protocol.Agents;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Delivery.Agents;

public sealed class ChatActivityTests : IDisposable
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
    private readonly LogRecorder _log = new();
    private readonly ILoggerFactory _loggerFactory;
    private readonly ReachableChats _reachableChats;
    private readonly IChatInbox _inbox = Substitute.For<IChatInbox>();
    private readonly ChatActivity _activity;

    public ChatActivityTests()
    {
        _reachableChats = new(_time);
        _loggerFactory = LoggerFactory.Create(builder => builder.AddProvider(_log));
        _activity = new(_reachableChats, _inbox, _time, _loggerFactory.CreateLogger<ChatActivity>());
    }

    public void Dispose()
    {
        _loggerFactory.Dispose();
    }

    [Fact(DisplayName = "Стан доставки пошкоджено: проєкт показується без оркестратора, у журналі — один запис на збій")]
    public void FillChats_WhenStateIsBroken()
    {
        LogLevel[] expectedLevels = [LogLevel.Error, LogLevel.Error];
        DomainException failure = new(ErrorCode.Internal, "broken");
        AgentChat chat = BuildChat("first", GroupId);
        _activity.AddSighting(chat, Link);
        bool isBroken = true;
        _inbox.FindOrchestrator(GroupId).Returns(_ => isBroken ? throw failure : chat);

        ProjectSummary broken = _activity.FillChats(Project);
        _activity.FillChats(Project);
        isBroken = false;
        ProjectSummary restored = _activity.FillChats(Project);
        isBroken = true;
        _activity.FillChats(Project);

        Assert.Equal(OrchestratorState.None, broken.Orchestrator);
        Assert.Equal(1, broken.ReachableChatCount);
        Assert.Equal(OrchestratorState.Reachable, restored.Orchestrator);
        Assert.Equal(expectedLevels, _log.Levels);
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
            SessionLink link = Link with { Address = chat.SessionId };
            _activity.AddSighting(chat, link);
        }

        _activity.AddSighting(closed, null);

        ProjectSummary summary = _activity.FillChats(Project);

        Assert.Equal(expected, summary.ReachableChatCount);
    }

    [Fact(DisplayName = "Оркестратор: не призначено, на зв'язку, закрито")]
    public void FillChats_ShowsOrchestrator()
    {
        OrchestratorState[] expected =
            [OrchestratorState.None, OrchestratorState.Reachable, OrchestratorState.Unreachable];
        AgentChat chat = BuildChat("first", GroupId);
        _activity.AddSighting(chat, Link);

        ProjectSummary none = _activity.FillChats(Project);
        _inbox.FindOrchestrator(GroupId).Returns(chat);
        ProjectSummary reachable = _activity.FillChats(Project);
        _activity.AddSighting(chat, null);
        ProjectSummary unreachable = _activity.FillChats(Project);

        OrchestratorState[] actual = [none.Orchestrator, reachable.Orchestrator, unreachable.Orchestrator];
        Assert.Equal(expected, actual);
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
