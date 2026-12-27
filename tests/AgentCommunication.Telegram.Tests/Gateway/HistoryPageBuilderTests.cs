using AgentCommunication.Telegram.Gateway;
using AgentCommunication.Telegram.Tests.Mocks;
using TL;
using Xunit;

namespace AgentCommunication.Telegram.Tests.Gateway;

public sealed class HistoryPageBuilderTests
{
    private const int ForeignId = 5;
    private const int OwnId = 6;

    [Fact(DisplayName = "Власне повідомлення від імені групи позначене вихідним, чуже — ні")]
    public void BuildPage_WhenAuthorIsAnonymous()
    {
        long[] expectedOutgoing = [OwnId];
        Message foreign = BuildAnonymous(ForeignId);
        Message own = BuildAnonymous(OwnId);
        own.flags = Message.Flags.out_;
        Messages_ChannelMessages history = new() { messages = [own, foreign], chats = [], users = [] };

        HistoryPage page = HistoryPageBuilder.BuildPage(history, OwnerSamples.BuildOwner());

        Assert.Equal(expectedOutgoing, page.OutgoingIds);
        Assert.Equal(OwnId, page.NewestId);
    }

    private static Message BuildAnonymous(int id)
    {
        return new()
        {
            id = id,
            peer_id = new PeerChannel { channel_id = 42 },
            message = "text",
            date = DateTime.UnixEpoch,
        };
    }
}
