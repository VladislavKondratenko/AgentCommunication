using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Delivery.Inbox;
using AgentCommunication.Protocol.Agents;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Delivery.Inbox;

public sealed class LetterWakeRuleTests
{
    private const long GroupId = -100;
    private const string Chat = "chat";

    [Theory(DisplayName = "Лист чатові: будять перетин, відповідь, слово власника й адресована задача; решта тиха")]
    [InlineData((int)InboxMessageKind.OverlappingClaim, false, true)]
    [InlineData((int)InboxMessageKind.ReplyToClaim, false, true)]
    [InlineData((int)InboxMessageKind.ReplyToMessage, false, true)]
    [InlineData((int)InboxMessageKind.OwnerReaction, true, true)]
    [InlineData((int)InboxMessageKind.Task, true, true)]
    [InlineData((int)InboxMessageKind.Task, false, true)]
    [InlineData((int)InboxMessageKind.PersonMessage, true, true)]
    [InlineData((int)InboxMessageKind.PersonMessage, false, false)]
    [InlineData((int)InboxMessageKind.ClaimNews, true, false)]
    [InlineData((int)InboxMessageKind.ClaimNews, false, false)]
    public void ShouldWake_WhenLetterIsAddressed(int kind, bool isFromOwner, bool expected)
    {
        Letter letter = BuildLetter((InboxMessageKind)kind, isFromOwner) with { SessionId = Chat };

        bool actual = LetterWakeRule.ShouldWake(letter, Chat);

        Assert.Equal(expected, actual);
    }

    [Theory(DisplayName = "Неадресована задача — з черги, без адресата чи адресована іншому — будить лише від власника")]
    [InlineData(null, false, true)]
    [InlineData(null, false, false)]
    [InlineData("other", false, true)]
    [InlineData("other", false, false)]
    [InlineData(Chat, true, true)]
    [InlineData(Chat, true, false)]
    public void ShouldWake_WhenTaskIsUnaddressed(string? sessionId, bool isFromQueue, bool isFromOwner)
    {
        Letter letter = BuildLetter(InboxMessageKind.Task, isFromOwner) with
        {
            SessionId = sessionId,
            IsFromQueue = isFromQueue,
        };

        bool actual = LetterWakeRule.ShouldWake(letter, Chat);

        Assert.Equal(isFromOwner, actual);
    }

    [Fact(DisplayName = "Чужа задача в черзі без адресата не будить нікого")]
    public void ShouldWake_WhenNobodyIsRecipient()
    {
        Letter letter = BuildLetter(InboxMessageKind.Task, isFromOwner: false);

        bool actual = LetterWakeRule.ShouldWake(letter, null);

        Assert.False(actual);
    }

    private static Letter BuildLetter(InboxMessageKind kind, bool isFromOwner)
    {
        GroupMessage message = new()
        {
            GroupId = GroupId,
            Id = 1,
            AuthorId = 1,
            AuthorName = "Author",
            Text = "text",
            SentAt = DateTimeOffset.UnixEpoch,
        };
        InboxMessage content = new() { Kind = kind, Message = message, IsFromOwner = isFromOwner };
        return new() { GroupId = GroupId, Content = content };
    }
}
