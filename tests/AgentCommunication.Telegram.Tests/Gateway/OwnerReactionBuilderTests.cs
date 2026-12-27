using AgentCommunication.Domain.Messages;
using AgentCommunication.Telegram.Gateway;
using AgentCommunication.Telegram.Tests.Mocks;
using TL;
using Xunit;

namespace AgentCommunication.Telegram.Tests.Gateway;

public sealed class OwnerReactionBuilderTests
{
    private const string Yes = "👍";
    private const string No = "👎";
    private const string Heart = "❤";
    private const long ForeignChannelId = 99;

    private static readonly ReactionQuery Query = new()
    {
        GroupId = MediaSamples.GroupId,
        MessageIds = [MediaSamples.MessageId],
    };

    [Theory(DisplayName = "👍 власника — так, 👎 — ні, зі знаком вигляду чи без нього; інша реакція поруч не заважає")]
    [InlineData(OwnerReaction.Yes, Yes)]
    [InlineData(OwnerReaction.Yes, "👍\uFE0F")]
    [InlineData(OwnerReaction.Yes, Yes, Heart)]
    [InlineData(OwnerReaction.No, No)]
    [InlineData(OwnerReaction.No, "👎\uFE0F")]
    public void BuildReactions_WhenOwnerAnswered(OwnerReaction expected, params string[] emojis)
    {
        ReactionCount[] own = [.. emojis.Select(BuildOwn)];
        Message message = BuildMessage(own);

        IReadOnlyDictionary<long, OwnerReaction> reactions = Build(message);

        KeyValuePair<long, OwnerReaction> actual = Assert.Single(reactions);
        Assert.Equal(MediaSamples.MessageId, actual.Key);
        Assert.Equal(expected, actual.Value);
    }

    [Theory(DisplayName = "Інші емодзі, обидві відповіді разом чи жодної реакції — відповіді немає")]
    [InlineData(Heart)]
    [InlineData(Yes, No)]
    [InlineData]
    public void BuildReactions_WhenAnswerIsUnclear(params string[] emojis)
    {
        ReactionCount[] own = [.. emojis.Select(BuildOwn)];
        Message message = BuildMessage(own);

        IReadOnlyDictionary<long, OwnerReaction> reactions = Build(message);

        Assert.Empty(reactions);
    }

    [Fact(DisplayName = "Реакція іншої людини не є відповіддю власника, хоч би скільки їх було")]
    public void BuildReactions_WhenReactionIsForeign()
    {
        Message message = BuildMessage(BuildForeign(Yes));

        IReadOnlyDictionary<long, OwnerReaction> reactions = Build(message);

        Assert.Empty(reactions);
    }

    [Fact(DisplayName = "Чужий 👍 не змінює 👎 власника")]
    public void BuildReactions_WhenOwnerDisagreesWithOthers()
    {
        Message message = BuildMessage(BuildForeign(Yes), BuildOwn(No));

        IReadOnlyDictionary<long, OwnerReaction> reactions = Build(message);

        Assert.Equal(OwnerReaction.No, reactions[MediaSamples.MessageId]);
    }

    [Fact(DisplayName = "Скорочені дані не кажуть, чия реакція: відповіді поки немає")]
    public void BuildReactions_WhenDataIsMinimal()
    {
        Message message = BuildMessage(BuildOwn(Yes));
        message.reactions.flags = MessageReactions.Flags.min;

        IReadOnlyDictionary<long, OwnerReaction> reactions = Build(message);

        Assert.Empty(reactions);
    }

    [Fact(DisplayName = "Власне емодзі-зображення, видалене, незапитане й повідомлення іншої групи відповіді не дають")]
    public void BuildReactions_WhenMessageIsUnsuitable()
    {
        ReactionCount custom = BuildOwn(Yes);
        custom.reaction = new ReactionCustomEmoji { document_id = 1 };
        Message withCustom = BuildMessage(custom);
        Message withoutReactions = MediaSamples.BuildMessage(media: null);
        Message foreignGroup = BuildMessage(BuildOwn(Yes));
        foreignGroup.peer_id = new PeerChannel { channel_id = ForeignChannelId };
        Message unrequested = BuildMessage(BuildOwn(Yes));
        unrequested.id = MediaSamples.MessageId + 1;
        MessageEmpty deleted = new() { id = MediaSamples.MessageId };

        IReadOnlyDictionary<long, OwnerReaction> reactions =
            Build(withCustom, withoutReactions, foreignGroup, unrequested, deleted);

        Assert.Empty(reactions);
    }

    private static IReadOnlyDictionary<long, OwnerReaction> Build(params MessageBase[] messages)
    {
        Messages_ChannelMessages answer = MediaSamples.BuildAnswer(messages);
        return OwnerReactionBuilder.BuildReactions(answer, Query);
    }

    private static Message BuildMessage(params ReactionCount[] results)
    {
        Message message = MediaSamples.BuildMessage(media: null);
        message.reactions = new() { results = results };
        return message;
    }

    private static ReactionCount BuildOwn(string emoji)
    {
        ReactionCount reaction = BuildForeign(emoji);
        reaction.flags = ReactionCount.Flags.has_chosen_order;
        return reaction;
    }

    private static ReactionCount BuildForeign(string emoji)
    {
        const int reactedCount = 3;
        ReactionEmoji reaction = new() { emoticon = emoji };
        return new() { reaction = reaction, count = reactedCount };
    }
}
