using AgentCommunication.Protocol.Agents;
using Xunit;

namespace AgentCommunication.Protocol.Tests.Agents;

public sealed class SessionLinkTests
{
    [Fact(DisplayName = "Ні канал, ні сесія з ним не друкують адреси й токена")]
    public void ToString_HidesSecrets()
    {
        const string address = "secret-address";
        const string token = "secret-token";
        SessionLink link = new() { Address = address, Token = token };
        AgentSession session = new() { SessionId = "chat", Folder = "C:/repo", Link = link };

        string text = $"{link} {session}";

        Assert.DoesNotContain(address, text, StringComparison.Ordinal);
        Assert.DoesNotContain(token, text, StringComparison.Ordinal);
    }
}
