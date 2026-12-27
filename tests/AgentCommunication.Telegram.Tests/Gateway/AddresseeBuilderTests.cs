using AgentCommunication.Domain.Messages;
using AgentCommunication.Telegram.Gateway;
using AgentCommunication.Telegram.Tests.Mocks;
using TL;
using Xunit;

namespace AgentCommunication.Telegram.Tests.Gateway;

public sealed class AddresseeBuilderTests
{
    private const long OtherId = 777;

    [Theory(DisplayName = "Власника впізнано за будь-яким його чинним іменем, хоч би в якому регістрі й після якого тегу")]
    [InlineData("@olena_dev полагодь вхід")]
    [InlineData("  @Olena_DEV полагодь вхід")]
    [InlineData("@petrenko полагодь вхід")]
    [InlineData("#task @olena_dev полагодь вхід")]
    [InlineData("#task: @olena_dev полагодь вхід")]
    [InlineData("#задача:@olena_dev, полагодь вхід")]
    [InlineData("#TASK\n@olena_dev\nполагодь вхід")]
    [InlineData("#task @ivan, @olena_dev полагодьте вхід")]
    [InlineData("#task @olena_dev @ivan полагодьте вхід")]
    public void BuildAddressee_WhenOwnerIsMentioned(string text)
    {
        MessageAddressee addressee = Build(text, FindUsernames(text));

        Assert.Equal(MessageAddressee.Owner, addressee);
    }

    [Theory(DisplayName = "Згадано лише інших; вимкнене ім'я власника теж уже не його, а схоже — чуже")]
    [InlineData("#task @ivan полагодь вхід")]
    [InlineData("#task @ivan: @maria полагодьте вхід")]
    [InlineData("#task @ivan полагодь вхід з @olena_dev")]
    [InlineData("#task @old_name полагодь вхід")]
    [InlineData("#task @olena_dev2 полагодь вхід")]
    public void BuildAddressee_WhenOthersAreMentioned(string text)
    {
        MessageAddressee addressee = Build(text, FindUsernames(text));

        Assert.Equal(MessageAddressee.Other, addressee);
    }

    [Theory(DisplayName = "Згадка не на початку адресатом не є")]
    [InlineData("")]
    [InlineData("#task")]
    [InlineData("#task полагодь вхід")]
    [InlineData("#task полагодь вхід разом з @olena_dev")]
    [InlineData("#task #urgent @olena_dev полагодь вхід")]
    [InlineData("#task 😀 @olena_dev полагодь вхід")]
    [InlineData("🤖 @olena_dev готово")]
    public void BuildAddressee_WhenNobodyIsMentionedAtStart(string text)
    {
        MessageAddressee addressee = Build(text, FindUsernames(text));

        Assert.Equal(MessageAddressee.None, addressee);
    }

    [Fact(DisplayName = "Те, чого Telegram не позначив згадкою, нею не є")]
    public void BuildAddressee_WhenEntityIsMissing()
    {
        const string text = "#task @olena_dev";
        MessageEntityHashtag tag = new() { offset = 0, length = 5 };
        MessageEntityBold bold = new() { offset = 6, length = 10 };

        MessageAddressee addressee = Build(text, tag, bold);

        Assert.Equal(MessageAddressee.None, addressee);
    }

    [Theory(DisplayName = "«#task@name» без пробілу: Telegram згадки не позначає, але адресата впізнано; далі — звичайні згадки")]
    [InlineData("#task@olena_dev полагодь вхід", MessageAddressee.Owner)]
    [InlineData("#задача@Petrenko: полагодь вхід", MessageAddressee.Owner)]
    [InlineData("#task@ivan полагодь вхід", MessageAddressee.Other)]
    [InlineData("#task@olena_dev2 полагодь вхід", MessageAddressee.Other)]
    [InlineData("#task@ivan @maria, @olena_dev полагодьте вхід", MessageAddressee.Owner)]
    [InlineData("#task@ivan полагодь вхід з @olena_dev", MessageAddressee.Other)]
    [InlineData("#task@ полагодь вхід", MessageAddressee.None)]
    [InlineData("#task@", MessageAddressee.None)]
    public void BuildAddressee_WhenMentionIsJoined(string text, MessageAddressee expected)
    {
        int tagLength = text.TakeWhile(x => char.IsWhiteSpace(x) is false).Count();
        MessageEntityHashtag tag = new() { offset = 0, length = tagLength };
        MessageEntity[] entities = [tag, .. FindUsernames(text).Where(x => x.offset >= tagLength)];

        MessageAddressee addressee = Build(text, entities);

        Assert.Equal(expected, addressee);
    }

    [Theory(DisplayName = "Людину без імені користувача впізнано за id, а не за показаним іменем")]
    [InlineData(OwnerSamples.Id, MessageAddressee.Owner)]
    [InlineData(OtherId, MessageAddressee.Other)]
    public void BuildAddressee_WhenMentionedById(long userId, MessageAddressee expected)
    {
        const string text = "#task Olena полагодь вхід";
        MessageEntityHashtag tag = new() { offset = 0, length = 5 };
        MessageEntityMentionName mention = new() { offset = 6, length = 5, user_id = userId };

        MessageAddressee addressee = Build(text, tag, mention);

        Assert.Equal(expected, addressee);
    }

    [Fact(DisplayName = "Емодзі в показаному імені займає два місця, і наступна згадка все одно знаходиться")]
    public void BuildAddressee_WhenNameHasEmoji()
    {
        const string name = "😀 Іван";
        const string text = $"#task {name}, @olena_dev полагодьте вхід";
        MessageEntityMentionName named = new()
        {
            offset = text.IndexOf(name, StringComparison.Ordinal),
            length = name.Length,
            user_id = OtherId,
        };
        MessageEntity[] entities = [named, .. FindUsernames(text)];

        MessageAddressee addressee = Build(text, entities);

        Assert.Equal(MessageAddressee.Owner, addressee);
    }

    [Theory(DisplayName = "Згадка поза текстом чи порожня нічого не ламає")]
    [InlineData(0, 0)]
    [InlineData(0, 100)]
    [InlineData(100, 5)]
    public void BuildAddressee_WhenEntityIsBroken(int offset, int length)
    {
        MessageEntityMention broken = new() { offset = offset, length = length };

        MessageAddressee addressee = Build("@olena_dev", broken);

        Assert.Equal(MessageAddressee.None, addressee);
    }

    [Fact(DisplayName = "Історія й дочитані зміни групи несуть адресата так само, як і нове повідомлення")]
    public void Build_WhenReadFromHistoryOrChanges()
    {
        const string text = "#task @olena_dev полагодь вхід";
        User owner = OwnerSamples.BuildOwner();
        Message source = BuildMessage(text, FindUsernames(text));
        UpdateEditChannelMessage edit = new() { message = source };
        Updates_ChannelDifference difference = new()
        {
            new_messages = [source],
            other_updates = [edit],
            chats = [],
            users = [],
        };

        HistoryPage page = HistoryPageBuilder.BuildPage(MediaSamples.BuildAnswer(source), owner);
        GroupChanges changes = GroupChangesBuilder.BuildChanges(difference, owner);

        IEnumerable<MessageAddressee?> changed = changes.Events.Select(x => x.Message?.Addressee);
        GroupMessage read = Assert.Single(page.Messages);
        Assert.Equal(MessageAddressee.Owner, read.Addressee);
        Assert.Equal([MessageAddressee.Owner, MessageAddressee.Owner], changed);
    }

    private static MessageAddressee Build(string text, params MessageEntity[] entities)
    {
        Message message = BuildMessage(text, entities);
        return AddresseeBuilder.BuildAddressee(message, OwnerSamples.BuildOwner());
    }

    private static Message BuildMessage(string text, MessageEntity[] entities)
    {
        Message message = MediaSamples.BuildMessage(media: null);
        message.message = text;
        message.entities = entities;
        return message;
    }

    // Те саме робить Telegram: позначає кожне «@ім'я» в тексті.
    private static MessageEntity[] FindUsernames(string text)
    {
        List<MessageEntity> mentions = [];
        int start = text.IndexOf('@');
        while (start >= 0)
        {
            int length = text[(start + 1)..].TakeWhile(x => char.IsLetterOrDigit(x) || x == '_').Count() + 1;
            MessageEntityMention mention = new() { offset = start, length = length };
            mentions.Add(mention);
            start = text.IndexOf('@', start + length);
        }

        return [.. mentions];
    }
}
