using AgentCommunication.Host.Features.Claims;
using AgentCommunication.Host.Features.Delivery.Inbox;
using AgentCommunication.Host.Tests.Features.Claims.Mocks;
using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Host.Tests.Features.Delivery.Mocks;

/// <summary>Чат першого проєкту з вигаданою адресою й токеном.</summary>
internal static class ReachableChatExample
{
    public const string Token = "session-token-secret";

    public static ReachableChat Build(string sessionId, DateTimeOffset lastSeenAt)
    {
        AgentChat chat = new() { SessionId = sessionId, GroupId = FakeGroup.GroupId };
        SessionLink link = new() { Address = $"address-{sessionId}", Token = Token };
        return new() { Chat = chat, Link = link, LastSeenAt = lastSeenAt };
    }
}
