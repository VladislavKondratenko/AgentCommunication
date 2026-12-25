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

    [Fact(DisplayName = "Збій старого каналу не прибирає нового, який чат уже встиг дати")]
    public void RemoveLink_WhenChatHasNewLink()
    {
        _chats.UpdateLink(_chat, Link);
        ReachableChat old = Assert.Single(_chats.GetAll());
        _chats.UpdateLink(_chat, NewLink);
        ReachableChat current = Assert.Single(_chats.GetAll());

        _chats.RemoveLink(old);
        bool isKept = _chats.IsReachable(_chat);
        _chats.RemoveLink(current);
        bool isReachable = _chats.IsReachable(_chat);

        Assert.True(isKept);
        Assert.False(isReachable);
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

    [Fact(DisplayName = "Групи поза переліком зникають, решта лишається")]
    public void RemoveOtherGroups_KeepsListedGroups()
    {
        AddChat("first", GroupId);
        AddChat("second", OtherGroupId);

        _chats.RemoveOtherGroups([GroupId]);

        Assert.Equal(1, _chats.CountChats(GroupId));
        Assert.Equal(0, _chats.CountChats(OtherGroupId));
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
        _chats.UpdateLink(chat, Link);
    }
}
