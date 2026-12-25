using AgentCommunication.Domain.Claims;
using AgentCommunication.Domain.Messages;
using AgentCommunication.Domain.Tests.Mocks;
using Xunit;

namespace AgentCommunication.Domain.Tests.Claims;

public sealed class ClaimHistoryReaderTests
{
    private const long ClaimId = 10;
    private const long ReplyId = 20;
    private const long SecondClaimId = 30;
    private const string DoneText = "🤖 Готово";
    private const string WithdrawnText = "🤖 Знято";
    private const string QuestionText = "Робота жива?";

    private static readonly DateTimeOffset StaleAt = GroupMessageFactory.SentAt.AddHours(24);

    private readonly ClaimHistoryReader _reader = new(new ClaimMessageParser());

    [Theory(DisplayName = "Відповідь автора закриває заявку, інша відповідь — ні")]
    [InlineData(DoneText, ClaimStatus.Done)]
    [InlineData(WithdrawnText, ClaimStatus.Withdrawn)]
    [InlineData(QuestionText, ClaimStatus.Active)]
    public void Read_WhenAuthorReplies(string replyText, ClaimStatus expected)
    {
        GroupMessage reply = GroupMessageFactory.BuildReply(ReplyId, ClaimId, replyText);

        Claim claim = ReadSingleClaim(StaleAt, reply);

        Assert.Equal(expected, claim.Status);
    }

    [Fact(DisplayName = "Чуже «Знято» заявку не знімає")]
    public void Read_WhenOtherAuthorCloses()
    {
        GroupMessage reply = GroupMessageFactory.BuildReply(ReplyId, ClaimId, WithdrawnText) with
        {
            AuthorId = GroupMessageFactory.OtherAuthorId,
        };

        Claim claim = ReadSingleClaim(GroupMessageFactory.SentAt, reply);

        Assert.Equal(ClaimStatus.Active, claim.Status);
    }

    [Fact(DisplayName = "«Готово» без відповіді саме на заявку її не закриває")]
    public void Read_WhenClosingIsNotReply()
    {
        GroupMessage message = GroupMessageFactory.BuildMessage(ReplyId, DoneText);

        Claim claim = ReadSingleClaim(GroupMessageFactory.SentAt, message);

        Assert.Equal(ClaimStatus.Active, claim.Status);
    }

    [Fact(DisplayName = "З двох закриттів діє перше")]
    public void Read_WhenClosedTwice()
    {
        const long LaterReplyId = 21;
        GroupMessage later = GroupMessageFactory.BuildReply(LaterReplyId, ClaimId, WithdrawnText);
        GroupMessage first = GroupMessageFactory.BuildReply(ReplyId, ClaimId, DoneText);

        Claim claim = ReadSingleClaim(GroupMessageFactory.SentAt, later, first);

        Assert.Equal(ClaimStatus.Done, claim.Status);
    }

    [Theory(DisplayName = "Через 24 години без відповідей заявка застаріла, але активна")]
    [InlineData(-1, false)]
    [InlineData(0, true)]
    public void Read_WhenClaimHasNoReplies(int shiftSeconds, bool expected)
    {
        DateTimeOffset now = StaleAt.AddSeconds(shiftSeconds);

        Claim claim = ReadSingleClaim(now);

        Assert.Equal(expected, claim.IsStale);
        Assert.Equal(ClaimStatus.Active, claim.Status);
    }

    [Fact(DisplayName = "Відповідь відсуває застарілість")]
    public void Read_WhenReplyIsRecent()
    {
        GroupMessage reply = GroupMessageFactory.BuildReply(ReplyId, ClaimId, QuestionText) with
        {
            SentAt = GroupMessageFactory.SentAt.AddHours(1),
        };

        Claim claim = ReadSingleClaim(StaleAt, reply);

        Assert.False(claim.IsStale);
    }

    [Fact(DisplayName = "Закрита заявка застарілою не буває")]
    public void Read_WhenOldClaimIsClosed()
    {
        GroupMessage reply = GroupMessageFactory.BuildReply(ReplyId, ClaimId, DoneText);

        Claim claim = ReadSingleClaim(StaleAt, reply);

        Assert.False(claim.IsStale);
    }

    [Fact(DisplayName = "З двох редакцій повідомлення діє остання, і заявка позначена відредагованою")]
    public void Read_WhenMessageIsEdited()
    {
        const string EditedZone = "src/Bar";
        string editedText = GroupMessageFactory.ClaimText.Replace("src/Foo", EditedZone);
        GroupMessage edited = GroupMessageFactory.BuildMessage(ClaimId, editedText) with
        {
            EditedAt = GroupMessageFactory.SentAt,
        };

        Claim claim = ReadSingleClaim(GroupMessageFactory.SentAt, edited);
        string zone = Assert.Single(claim.Details.Zone);

        Assert.True(claim.IsEdited);
        Assert.Equal(EditedZone, zone);
    }

    [Fact(DisplayName = "Перестановка історії не змінює результат, а заявки йдуть за id")]
    public void Read_WhenHistoryIsReordered()
    {
        GroupMessage first = GroupMessageFactory.BuildMessage(ClaimId, GroupMessageFactory.ClaimText);
        GroupMessage reply = GroupMessageFactory.BuildReply(ReplyId, ClaimId, DoneText);
        GroupMessage second = GroupMessageFactory.BuildMessage(SecondClaimId, GroupMessageFactory.ClaimText);
        long[] expectedIds = [ClaimId, SecondClaimId];

        IReadOnlyList<Claim> direct = _reader.Read([first, reply, second], StaleAt);
        IReadOnlyList<Claim> reordered = _reader.Read([second, reply, first], StaleAt);
        IEnumerable<long> directIds = direct.Select(x => x.Id);
        IEnumerable<long> reorderedIds = reordered.Select(x => x.Id);

        Assert.Equal(expectedIds, directIds);
        Assert.Equivalent(direct, reordered, strict: true);
        Assert.Equal(expectedIds, reorderedIds);
    }

    private Claim ReadSingleClaim(DateTimeOffset now, params GroupMessage[] otherMessages)
    {
        GroupMessage message = GroupMessageFactory.BuildMessage(ClaimId, GroupMessageFactory.ClaimText);
        IReadOnlyList<Claim> claims = _reader.Read([message, .. otherMessages], now);

        return Assert.Single(claims);
    }
}
