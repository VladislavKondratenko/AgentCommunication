using AgentCommunication.Domain.Errors;
using AgentCommunication.Domain.Messages;
using AgentCommunication.Telegram.Connection;
using AgentCommunication.Telegram.Gateway;
using AgentCommunication.Telegram.Messaging;
using AgentCommunication.Telegram.Notices;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Xunit;

namespace AgentCommunication.Telegram.Tests.Messaging;

public sealed class ReactionReadingTests
{
    private const long GroupId = -1000000000042;
    private const long MessageId = 7;
    private const long TooLongId = 1L + int.MaxValue;

    private static readonly ReactionQuery Query = new() { GroupId = GroupId, MessageIds = [MessageId] };

    private readonly ITelegramGateway _gateway = Substitute.For<ITelegramGateway>();
    private readonly IGroupWhitelist _whitelist = Substitute.For<IGroupWhitelist>();
    private readonly GatewayHolder _holder = new();
    private readonly GroupMessenger _messenger;

    public ReactionReadingTests()
    {
        _whitelist.IsAllowed(GroupId).Returns(true);
        _holder.SetCurrent(_gateway);
        _messenger = new(_holder, _whitelist, new HistoryReader(), Substitute.For<IMessageSender>());
    }

    [Fact(DisplayName = "Реакції дозволеної групи повертаються як є; неможливе id до Telegram не йде")]
    public async Task Read_WhenGroupIsAllowed()
    {
        List<ReactionQuery> requested = [];
        IReadOnlyDictionary<long, OwnerReaction> expected =
            new Dictionary<long, OwnerReaction> { [MessageId] = OwnerReaction.Yes };
        _gateway
            .ReadOwnerReactionsAsync(Arg.Do<ReactionQuery>(requested.Add), Arg.Any<CancellationToken>())
            .Returns(expected);
        ReactionQuery query = Query with { MessageIds = [0, MessageId, TooLongId] };

        IReadOnlyDictionary<long, OwnerReaction> actual =
            await _messenger.ReadOwnerReactionsAsync(query, CancellationToken.None);

        ReactionQuery sent = Assert.Single(requested);
        Assert.Equal(GroupId, sent.GroupId);
        Assert.Equal(Query.MessageIds, sent.MessageIds);
        Assert.Same(expected, actual);
    }

    [Fact(DisplayName = "Без жодного можливого id звернення до Telegram немає")]
    public async Task Read_WhenNothingIsRequested()
    {
        ReactionQuery query = Query with { MessageIds = [TooLongId] };

        IReadOnlyDictionary<long, OwnerReaction> actual =
            await _messenger.ReadOwnerReactionsAsync(query, CancellationToken.None);

        Assert.Empty(actual);
        await _gateway.DidNotReceiveWithAnyArgs().ReadOwnerReactionsAsync(Query, default);
    }

    [Fact(DisplayName = "Білий список перевіряється раніше за з'єднання: чужа група не читається")]
    public async Task Read_WhenGroupIsNotAllowed()
    {
        _whitelist.IsAllowed(GroupId).Returns(false);
        _holder.ClearCurrent();

        await AssertFailedAsync(ErrorCode.GroupNotAllowed);
    }

    [Fact(DisplayName = "Втрата з'єднання — помилка зв'язку, а не «реакції немає»")]
    public async Task Read_WhenConnectionIsLost()
    {
        GatewayException failure = new(GatewayFailure.Unavailable, NoticeCode.NoConnection);
        _gateway.ReadOwnerReactionsAsync(Arg.Any<ReactionQuery>(), Arg.Any<CancellationToken>()).ThrowsAsync(failure);

        await AssertFailedAsync(ErrorCode.NotConnected);
    }

    private async Task AssertFailedAsync(ErrorCode expectedCode)
    {
        DomainException exception = await Assert.ThrowsAsync<DomainException>(
            () => _messenger.ReadOwnerReactionsAsync(Query, CancellationToken.None).AsTask());
        Assert.Equal(expectedCode, exception.Code);
    }
}
