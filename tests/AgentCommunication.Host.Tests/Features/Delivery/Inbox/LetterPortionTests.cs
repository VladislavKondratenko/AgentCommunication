using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Delivery.Inbox;
using AgentCommunication.Protocol.Agents;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Delivery.Inbox;

public sealed class LetterPortionTests
{
    private const long GroupId = -100;

    // Із запасом 500 на обгортку в порцію вміщується рівно два таких листи.
    private const int HalfLength = 2000;

    [Fact(DisplayName = "Спершу важливіше, у межах виду — старше; результат — за номером")]
    public void SelectNext_PrefersImportant()
    {
        long[][] expected = [[4, 5], [3, 6], [2, 7], [1]];
        List<Letter> unread =
        [
            BuildLetter(1, InboxMessageKind.ClaimNews),
            BuildLetter(2, InboxMessageKind.PersonMessage),
            BuildLetter(3, InboxMessageKind.ReplyToMessage),
            BuildLetter(4, InboxMessageKind.Task),
            BuildLetter(5, InboxMessageKind.Task),
            BuildLetter(6, InboxMessageKind.OverlappingClaim),
            BuildLetter(7, InboxMessageKind.PersonMessage),
        ];

        List<long[]> portions = [];
        while (unread.Count > 0)
        {
            IReadOnlyList<Letter> portion = LetterPortion.SelectNext(unread);
            long[] messageIds = [.. portion.Select(x => x.Content.Message.Id)];
            portions.Add(messageIds);
            unread.RemoveAll(portion.Contains);
        }

        Assert.Equal(expected, portions);
    }

    [Theory(DisplayName = "Межа — 5000 разом з обгорткою; лист, довший за неї, віддається сам")]
    [InlineData(HalfLength, 2)]
    [InlineData(HalfLength + 1, 1)]
    [InlineData(6000, 1)]
    public void SelectNext_WhenLengthIsNearLimit(int secondLength, int expectedCount)
    {
        Letter first = BuildLetter(1, InboxMessageKind.Task, secondLength);
        Letter second = BuildLetter(2, InboxMessageKind.Task);

        IReadOnlyList<Letter> portion = LetterPortion.SelectNext([first, second]);

        Assert.Equal(expectedCount, portion.Count);
        Assert.Same(first, portion[0]);
    }

    [Fact(DisplayName = "Розшифроване голосове рахується в розмір порції так само, як текст")]
    public void SelectNext_WhenVoiceHasTranscript()
    {
        string transcript = new('x', HalfLength + 1);
        MessageAttachment voice = new() { Kind = AttachmentKind.Voice, Transcript = transcript };
        Letter empty = BuildLetter(1, InboxMessageKind.Task, 0);
        GroupMessage message = empty.Content.Message with { Attachment = voice };
        InboxMessage content = empty.Content with { Message = message };
        Letter first = empty with { Content = content };
        Letter second = BuildLetter(2, InboxMessageKind.Task);

        IReadOnlyList<Letter> portion = LetterPortion.SelectNext([first, second]);

        Assert.Same(first, Assert.Single(portion));
    }

    [Fact(DisplayName = "Чужа задача, на яку відповів власник, рахується в розмір порції разом із відповіддю")]
    public void SelectNext_WhenLetterHasAnsweredTask()
    {
        Letter task = BuildLetter(1, InboxMessageKind.Task);
        Letter answer = BuildLetter(2, InboxMessageKind.Task, 0);
        InboxMessage content = answer.Content with { AnsweredTask = task.Content.Message };
        Letter first = answer with { Content = content };
        Letter second = BuildLetter(3, InboxMessageKind.Task);

        IReadOnlyList<Letter> portion = LetterPortion.SelectNext([first, second]);

        Assert.Same(first, Assert.Single(portion));
    }

    [Fact(DisplayName = "Листи про одне повідомлення йдуть разом і рахуються один раз")]
    public void SelectNext_WhenMessageHasSeveralLetters()
    {
        const int longLength = 4500;
        Letter first = BuildLetter(1, InboxMessageKind.OverlappingClaim, longLength) with { SessionId = "first" };
        Letter second = first with { SessionId = "second" };

        IReadOnlyList<Letter> portion = LetterPortion.SelectNext([first, second]);

        Assert.Equal([first, second], portion);
    }

    [Fact(DisplayName = "Непрочитаного немає — порція порожня")]
    public void SelectNext_WhenNothingIsUnread()
    {
        IReadOnlyList<Letter> portion = LetterPortion.SelectNext([]);

        Assert.Empty(portion);
    }

    private static Letter BuildLetter(long messageId, InboxMessageKind kind)
    {
        return BuildLetter(messageId, kind, HalfLength);
    }

    private static Letter BuildLetter(long messageId, InboxMessageKind kind, int length)
    {
        GroupMessage message = new()
        {
            GroupId = GroupId,
            Id = messageId,
            AuthorId = 1,
            AuthorName = "Owner",
            Text = new('x', length),
            SentAt = DateTimeOffset.UnixEpoch,
        };
        InboxMessage content = new() { Kind = kind, Message = message, IsFromOwner = true };
        return new() { GroupId = GroupId, Content = content };
    }
}
