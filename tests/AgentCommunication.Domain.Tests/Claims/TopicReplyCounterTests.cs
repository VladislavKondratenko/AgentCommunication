using AgentCommunication.Domain.Claims;
using AgentCommunication.Domain.Messages;
using AgentCommunication.Domain.Tests.Mocks;
using Xunit;

namespace AgentCommunication.Domain.Tests.Claims;

public sealed class TopicReplyCounterTests
{
    private const long ClaimId = 10;
    private const long FirstId = 11;
    private const long SecondId = 12;
    private const long ThirdId = 13;
    private const long FourthId = 14;
    private const long MissingId = 5;
    private const string AgentText = "🤖 Беру лише вхід";
    private const string PersonText = "Домовились";

    private readonly TopicReplyCounter _counter = new(new ClaimMessageParser());

    [Fact(DisplayName = "Рахуються лише свої відповіді на будь-якій глибині теми, порядок історії не важить")]
    public void CountReplies_WhenTopicIsDeep()
    {
        const int expected = 2;
        GroupMessage[] history =
        [
            BuildClaim(),
            GroupMessageFactory.BuildReply(FirstId, ClaimId, AgentText),
            GroupMessageFactory.BuildReply(SecondId, FirstId, AgentText),
            GroupMessageFactory.BuildReply(ThirdId, SecondId, AgentText),
        ];
        HashSet<long> ownIds = [FirstId, ThirdId];
        GroupMessage[] reversed = [.. history.Reverse()];

        int count = _counter.CountReplies(history, SecondId, BuildReplies(ownIds));
        int reversedCount = _counter.CountReplies(reversed, SecondId, BuildReplies(ownIds));

        Assert.Equal(expected, count);
        Assert.Equal(expected, reversedCount);
    }

    [Fact(DisplayName = "Обидва чати рахують у спільній темі кожен своє, хоч би від якого її повідомлення")]
    public void CountReplies_WhenBothSidesCount()
    {
        const int firstExpected = 2;
        const int secondExpected = 1;
        GroupMessage[] history =
        [
            BuildClaim(),
            GroupMessageFactory.BuildReply(FirstId, ClaimId, AgentText),
            GroupMessageFactory.BuildReply(SecondId, FirstId, AgentText),
            GroupMessageFactory.BuildReply(ThirdId, SecondId, AgentText),
        ];
        long[] targets = [ClaimId, FirstId, SecondId, ThirdId];
        HashSet<long> firstIds = [FirstId, ThirdId];
        HashSet<long> secondIds = [SecondId];

        IEnumerable<int> first = targets.Select(x => _counter.CountReplies(history, x, BuildReplies(firstIds)));
        IEnumerable<int> second = targets.Select(x => _counter.CountReplies(history, x, BuildReplies(secondIds)));

        Assert.All(first, x => Assert.Equal(firstExpected, x));
        Assert.All(second, x => Assert.Equal(secondExpected, x));
    }

    [Fact(DisplayName = "Людське повідомлення будь-де в темі починає лік знову")]
    public void CountReplies_WhenPersonWrites()
    {
        GroupMessage[] history =
        [
            BuildClaim(),
            GroupMessageFactory.BuildReply(FirstId, ClaimId, AgentText),
            GroupMessageFactory.BuildReply(SecondId, ClaimId, PersonText),
            GroupMessageFactory.BuildReply(ThirdId, FirstId, AgentText),
        ];
        HashSet<long> ownIds = [FirstId, ThirdId];

        int count = _counter.CountReplies(history, FirstId, BuildReplies(ownIds));

        Assert.Equal(1, count);
    }

    [Fact(DisplayName = "Інша тема, закриття й людське повідомлення поза темою не впливають на лік")]
    public void CountReplies_WhenOtherTopicsExist()
    {
        GroupMessage[] history =
        [
            BuildClaim(),
            GroupMessageFactory.BuildReply(FirstId, ClaimId, AgentText),
            GroupMessageFactory.BuildReply(SecondId, ClaimId, "🤖 Готово"),
            GroupMessageFactory.BuildMessage(ThirdId, AgentText),
            GroupMessageFactory.BuildMessage(FourthId, PersonText),
        ];
        HashSet<long> ownIds = [FirstId, SecondId, ThirdId];

        int count = _counter.CountReplies(history, ClaimId, BuildReplies(ownIds));

        Assert.Equal(1, count);
    }

    [Theory(DisplayName = "Ціль — людське повідомлення або її немає: межі немає")]
    [InlineData(SecondId)]
    [InlineData(MissingId)]
    public void CountReplies_WhenTargetHasNoLimit(long targetId)
    {
        GroupMessage[] history =
        [
            BuildClaim(),
            GroupMessageFactory.BuildReply(SecondId, ClaimId, PersonText),
            GroupMessageFactory.BuildReply(ThirdId, SecondId, AgentText),
        ];
        HashSet<long> ownIds = [ThirdId];

        int count = _counter.CountReplies(history, targetId, BuildReplies(ownIds));

        Assert.Equal(0, count);
    }

    [Fact(DisplayName = "Цикл у посиланнях не зациклює лік, а видалений корінь не ділить теми")]
    public void CountReplies_WhenLinksAreBroken()
    {
        const int expected = 2;
        GroupMessage[] cycle =
        [
            GroupMessageFactory.BuildReply(FirstId, SecondId, AgentText),
            GroupMessageFactory.BuildReply(SecondId, FirstId, AgentText),
        ];
        GroupMessage[] orphans =
        [
            GroupMessageFactory.BuildReply(FirstId, MissingId, AgentText),
            GroupMessageFactory.BuildReply(SecondId, MissingId, AgentText),
        ];
        HashSet<long> ownIds = [FirstId, SecondId];

        int cycleCount = _counter.CountReplies(cycle, SecondId, BuildReplies(ownIds));
        int orphanCount = _counter.CountReplies(orphans, SecondId, BuildReplies(ownIds));

        Assert.Equal(expected, cycleCount);
        Assert.Equal(expected, orphanCount);
    }

    [Theory(DisplayName = "Запитання, на яке власник відповів, і все до нього не рахуються; запитання з іншої теми нічого не змінює")]
    [InlineData(SecondId, 1)]
    [InlineData(FourthId, 3)]
    public void CountReplies_WhenQuestionIsAnswered(long answeredId, int expected)
    {
        GroupMessage[] history =
        [
            BuildClaim(),
            GroupMessageFactory.BuildReply(FirstId, ClaimId, AgentText),
            GroupMessageFactory.BuildReply(SecondId, ClaimId, AgentText),
            GroupMessageFactory.BuildReply(ThirdId, ClaimId, AgentText),
            GroupMessageFactory.BuildMessage(FourthId, AgentText),
        ];
        HashSet<long> ownIds = [FirstId, SecondId, ThirdId];
        OwnReplies own = BuildReplies(ownIds) with { AnsweredQuestionIds = new HashSet<long> { answeredId } };

        int count = _counter.CountReplies(history, ClaimId, own);

        Assert.Equal(expected, count);
    }

    private static OwnReplies BuildReplies(IReadOnlySet<long> replyIds)
    {
        return new() { ReplyIds = replyIds, AnsweredQuestionIds = new HashSet<long>() };
    }

    private static GroupMessage BuildClaim()
    {
        return GroupMessageFactory.BuildMessage(ClaimId, GroupMessageFactory.ClaimText);
    }
}
