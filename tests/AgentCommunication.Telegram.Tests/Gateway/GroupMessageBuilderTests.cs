using AgentCommunication.Domain.Messages;
using AgentCommunication.Telegram.Gateway;
using AgentCommunication.Telegram.Tests.Mocks;
using TL;
using Xunit;

namespace AgentCommunication.Telegram.Tests.Gateway;

public sealed class GroupMessageBuilderTests
{
    private const long GroupId = -1000000000042;
    private const int TargetId = 5;
    private const int TopicId = 3;

    private static readonly DateTime EditTime = new(2026, 12, 25, 10, 0, 0, DateTimeKind.Utc);

    [Theory(DisplayName = "Реакція не рахується редагуванням")]
    [InlineData(false)]
    [InlineData(true)]
    public void BuildMessage_WhenEditDateIsSet(bool isHidden)
    {
        Message source = BuildSource();
        source.edit_date = EditTime;
        source.flags = isHidden
            ? Message.Flags.has_edit_date | Message.Flags.edit_hide
            : Message.Flags.has_edit_date;

        GroupMessage message = GroupMessageBuilder.BuildMessage(source, author: null, OwnerSamples.BuildOwner());

        bool isShownAsOriginal = message.EditedAt is null;
        Assert.Equal(isHidden, isShownAsOriginal);
    }

    [Fact(DisplayName = "Анонімний адміністратор: автором є сама група, а не людина")]
    public void BuildMessage_WhenAuthorIsMissing()
    {
        GroupMessage message = GroupMessageBuilder.BuildMessage(BuildSource(), author: null, OwnerSamples.BuildOwner());

        Assert.Equal(GroupId, message.AuthorId);
    }

    [Fact(DisplayName = "Відповідь зберігає id, а сама лише належність до теми відповіддю не є")]
    public void BuildMessage_WhenReplyOrTopic()
    {
        Message reply = BuildSource();
        reply.reply_to = new MessageReplyHeader { reply_to_msg_id = TargetId };
        Message inTopic = BuildSource();
        inTopic.reply_to = new MessageReplyHeader
        {
            reply_to_msg_id = TopicId,
            flags = MessageReplyHeader.Flags.forum_topic,
        };

        GroupMessage replyMessage = GroupMessageBuilder.BuildMessage(reply, author: null, OwnerSamples.BuildOwner());
        GroupMessage topicMessage = GroupMessageBuilder.BuildMessage(inTopic, author: null, OwnerSamples.BuildOwner());

        Assert.Equal(TargetId, replyMessage.ReplyToId);
        Assert.Null(topicMessage.ReplyToId);
    }

    private static Message BuildSource()
    {
        return new()
        {
            id = 1,
            peer_id = new PeerChannel { channel_id = 42 },
            message = "text",
            date = DateTime.UnixEpoch,
        };
    }
}
