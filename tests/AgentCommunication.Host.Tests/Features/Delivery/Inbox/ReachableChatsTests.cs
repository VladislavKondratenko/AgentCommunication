using AgentCommunication.Host.Features.Claims;
using AgentCommunication.Host.Features.Delivery.Inbox;
using AgentCommunication.Protocol.Agents;
using Microsoft.Extensions.Time.Testing;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Delivery.Inbox;

public sealed class ReachableChatsTests
{
    private const long GroupId = 1;
    private const long OtherGroupId = 2;

    private static readonly SessionLink Link = BuildLink("first");
    private static readonly SessionLink NewLink = BuildLink("second");

    private readonly FakeTimeProvider _time = new();
    private readonly AgentChat _chat = BuildChat("chat", GroupId);
    private readonly ReachableChats _chats;

    public ReachableChatsTests()
    {
        _chats = new(_time);
    }

    [Fact(DisplayName = "Звернення без каналу прибирає старий запис чату")]
    public void UpdateLink_WhenLinkIsMissing()
    {
        _chats.UpdateLink(_chat, Link);
        bool wasReachable = _chats.IsReachable(_chat);

        _chats.UpdateLink(_chat, null);
        bool isReachable = _chats.IsReachable(_chat);

        Assert.True(wasReachable);
        Assert.False(isReachable);
    }

    [Fact(DisplayName = "Новий канал сповіщає про зміну, повторне звернення з тим самим — ні")]
    public void UpdateLink_PublishesOnlyNewLink()
    {
        Task first = _chats.GetNextChange();
        _chats.UpdateLink(_chat, Link);
        Task repeated = _chats.GetNextChange();
        _chats.UpdateLink(_chat, Link);
        bool wasPublished = repeated.IsCompleted;
        _chats.UpdateLink(_chat, NewLink);

        Assert.True(first.IsCompleted);
        Assert.False(wasPublished);
        Assert.True(repeated.IsCompleted);
    }

    [Fact(DisplayName = "Збої старого каналу не рахуються новому, який чат уже встиг дати")]
    public void AddFailure_WhenChatHasNewLink()
    {
        _chats.UpdateLink(_chat, Link);
        ReachableChat old = Assert.Single(_chats.GetAll());
        _chats.AddFailure(old);
        ReachableChat failed = Assert.Single(_chats.GetAll());
        _chats.UpdateLink(_chat, NewLink);

        _chats.AddFailure(failed);
        _chats.AddFailure(old);

        ReachableChat current = Assert.Single(_chats.GetAll());
        Assert.Equal(0, current.FailureCount);
    }

    [Fact(DisplayName = "Канал прибирає друга невдача поспіль; звернення чату з тим самим каналом ліку не обнуляє")]
    public void AddFailure_WhenRepeated()
    {
        _chats.UpdateLink(_chat, Link);
        ReachableChat first = Assert.Single(_chats.GetAll());
        _chats.AddFailure(first);
        _chats.UpdateLink(_chat, Link);
        ReachableChat second = Assert.Single(_chats.GetAll());
        Task change = _chats.GetNextChange();

        _chats.AddFailure(second);

        Assert.False(_chats.IsReachable(_chat));
        Assert.True(change.IsCompleted);
    }

    [Fact(DisplayName = "Успіх між невдачами обнуляє лік: чат лишається досяжним")]
    public void ResetFailures_BetweenFailures()
    {
        _chats.UpdateLink(_chat, Link);
        ReachableChat first = Assert.Single(_chats.GetAll());
        _chats.AddFailure(first);
        ReachableChat second = Assert.Single(_chats.GetAll());

        _chats.ResetFailures(second);
        ReachableChat third = Assert.Single(_chats.GetAll());
        _chats.AddFailure(third);

        Assert.True(_chats.IsReachable(_chat));
    }

    [Fact(DisplayName = "Перевірка й сигнал, що не вдалися одночасно, — одна невдача: ноутбук міг щойно прокинутися")]
    public void AddFailure_WhenAttemptsAreSimultaneous()
    {
        _chats.UpdateLink(_chat, Link);
        ReachableChat attempted = Assert.Single(_chats.GetAll());

        _chats.AddFailure(attempted);
        _chats.AddFailure(attempted);

        Assert.True(_chats.IsReachable(_chat));
    }

    [Fact(DisplayName = "Наступник — лише чат із тією самою адресою, навіть якщо попередній канал уже прибрано")]
    public void IsSuccessor_ComparesLastAddress()
    {
        AgentChat cleared = BuildChat("cleared", GroupId);
        AgentChat other = BuildChat("other", GroupId);
        _chats.UpdateLink(_chat, Link);
        _chats.UpdateLink(_chat, null);
        _chats.UpdateLink(cleared, Link);
        _chats.UpdateLink(other, NewLink);

        bool isClearedSuccessor = _chats.IsSuccessor(_chat, cleared);
        bool isOtherSuccessor = _chats.IsSuccessor(_chat, other);

        Assert.True(isClearedSuccessor);
        Assert.False(isOtherSuccessor);
    }

    [Fact(DisplayName = "Чати групи — від найсвіжішого, за однакового часу — за ідентифікатором; чужих немає")]
    public void FindInGroup_ReturnsLatestFirst()
    {
        string[] expected = ["latest", "a", "b"];
        TimeSpan pause = TimeSpan.FromSeconds(1);
        AddChat("b", GroupId);
        AddChat("a", GroupId);
        AddChat("latest", GroupId);
        AddChat("other", OtherGroupId);
        _time.Advance(pause);
        AddChat("latest", GroupId);

        IEnumerable<string> actual = _chats.FindInGroup(GroupId).Select(x => x.Chat.SessionId);

        Assert.Equal(expected, actual);
    }

    [Fact(DisplayName = "Після /clear та сама адреса має нову сесію: старої немає в жодній групі, інші чати лишаються")]
    public void UpdateLink_WhenSessionIsReplaced()
    {
        const string newSession = "new";
        AgentChat elsewhere = BuildChat("chat", OtherGroupId);
        AgentChat replacing = BuildChat(newSession, GroupId);
        AddChat("neighbor", GroupId);
        _chats.UpdateLink(_chat, Link);
        _chats.UpdateLink(elsewhere, Link);
        bool wasReachable = _chats.IsReachable(_chat);

        _chats.UpdateLink(replacing, Link);

        IEnumerable<string> remaining = _chats.GetAll().Select(x => x.Chat.SessionId);
        Assert.True(wasReachable);
        Assert.Equal(["neighbor", newSession], remaining);
    }

    [Fact(DisplayName = "Групи поза переліком зникають, решта лишається")]
    public void RemoveOtherGroups_KeepsListedGroups()
    {
        AddChat("first", GroupId);
        AddChat("second", OtherGroupId);

        _chats.RemoveOtherGroups([GroupId]);

        Assert.Equal(1, _chats.CountChats(GroupId));
        Assert.Equal(0, _chats.CountChats(OtherGroupId));
    }

    [Fact(DisplayName = "Відновлений чат має свій час звернення, без попередніх невдач, і сповіщає про зміну")]
    public void RestoreChats_WhenListIsEmpty()
    {
        const int failureCount = 1;
        DateTimeOffset seenAt = _time.GetUtcNow().AddMinutes(-1);
        ReachableChat expected = new() { Chat = _chat, Link = Link, LastSeenAt = seenAt };
        ReachableChat saved = expected with { FailureCount = failureCount };
        Task change = _chats.GetNextChange();

        _chats.RestoreChats([saved]);

        ReachableChat restored = Assert.Single(_chats.GetAll());
        Assert.Equal(expected, restored);
        Assert.True(change.IsCompleted);
    }

    [Fact(DisplayName = "Чат, що вже звернувся сам, відновлення не перезаписує")]
    public void RestoreChats_WhenChatIsKnown()
    {
        DateTimeOffset seenAt = _time.GetUtcNow().AddMinutes(-1);
        ReachableChat saved = new() { Chat = _chat, Link = Link, LastSeenAt = seenAt };
        _chats.UpdateLink(_chat, NewLink);
        ReachableChat known = Assert.Single(_chats.GetAll());

        _chats.RestoreChats([saved]);

        ReachableChat remaining = Assert.Single(_chats.GetAll());
        Assert.Equal(known, remaining);
    }

    [Fact(DisplayName = "Чат уже звернувся без каналу: пізнє відновлення старого каналу не повертає")]
    public void RestoreChats_WhenChatCameWithoutLink()
    {
        ReachableChat saved = new() { Chat = _chat, Link = Link, LastSeenAt = _time.GetUtcNow() };
        _chats.UpdateLink(_chat, null);

        _chats.RestoreChats([saved]);

        Assert.Empty(_chats.GetAll());
    }

    [Fact(DisplayName = "За тією самою адресою вже інша сесія: старої не відновлено, а нова — її наступник")]
    public void RestoreChats_WhenAddressIsTaken()
    {
        AgentChat cleared = BuildChat("cleared", GroupId);
        ReachableChat saved = new() { Chat = _chat, Link = Link, LastSeenAt = _time.GetUtcNow() };
        _chats.UpdateLink(cleared, Link);

        _chats.RestoreChats([saved]);

        bool isSuccessor = _chats.IsSuccessor(_chat, cleared);
        ReachableChat remaining = Assert.Single(_chats.GetAll());
        Assert.Equal(cleared, remaining.Chat);
        Assert.True(isSuccessor);
    }

    [Fact(DisplayName = "Відновлений чат після /clear замінює нова сесія з тією самою адресою")]
    public void IsSuccessor_WhenPreviousIsRestored()
    {
        AgentChat cleared = BuildChat("cleared", GroupId);
        ReachableChat saved = new() { Chat = _chat, Link = Link, LastSeenAt = _time.GetUtcNow() };
        _chats.RestoreChats([saved]);

        _chats.UpdateLink(cleared, Link);

        bool isSuccessor = _chats.IsSuccessor(_chat, cleared);
        Assert.True(isSuccessor);
        Assert.False(_chats.IsReachable(_chat));
    }

    private static AgentChat BuildChat(string sessionId, long groupId)
    {
        return new() { SessionId = sessionId, GroupId = groupId };
    }

    private static SessionLink BuildLink(string address)
    {
        return new() { Address = address, Token = "token" };
    }

    private void AddChat(string sessionId, long groupId)
    {
        AgentChat chat = BuildChat(sessionId, groupId);
        SessionLink link = BuildLink(sessionId);
        _chats.UpdateLink(chat, link);
    }
}
