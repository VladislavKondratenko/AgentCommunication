using AgentCommunication.Telegram.Feed;
using AgentCommunication.Telegram.Gateway;
using AgentCommunication.Telegram.Notices;
using AgentCommunication.Telegram.Tests.Mocks;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Xunit;

namespace AgentCommunication.Telegram.Tests.Feed;

public sealed class FeedPumpTests
{
    private const long GroupId = -1000000000042;
    private const long ForeignGroupId = -1000000000099;
    private const int StartPosition = 100;

    private readonly List<long> _published = [];
    private readonly IGroupEventPublisher _publisher = Substitute.For<IGroupEventPublisher>();
    private readonly FeedPump _pump;

    public FeedPumpTests()
    {
        IGroupWhitelist whitelist = Substitute.For<IGroupWhitelist>();
        whitelist.IsAllowed(GroupId).Returns(true);
        _publisher.When(x => x.Publish(Arg.Any<GroupEvent>())).Do(call =>
        {
            GroupEvent published = call.Arg<GroupEvent>();
            _published.Add(published.MessageId);
        });
        _pump = new(whitelist, _publisher, NullLogger<FeedPump>.Instance);
    }

    [Fact(DisplayName = "Події за порядком ідуть у стрічку, повторні пропускаються")]
    public async Task RunAsync_WhenSignalRepeats()
    {
        long[] expected = [1, 2];
        FakeGateway gateway = CreateGateway();
        gateway.AddSignal(BuildSignal(101, 1));
        gateway.AddSignal(BuildSignal(101, 1));
        gateway.AddSignal(BuildSignal(102, 2));

        await RunUntilLostAsync(gateway);

        Assert.Equal(expected, _published);
        Assert.Empty(gateway.RequestedPositions);
    }

    [Fact(DisplayName = "Пропуск у нумерації: втрачене дочитується, а подія, що його виявила, не дублюється")]
    public async Task RunAsync_WhenSignalIsMissed()
    {
        long[] expected = [1, 2, 3, 4];
        FakeGateway gateway = CreateGateway(BuildChanges(102, false, 1, 2), BuildChanges(103, true, 3));
        gateway.AddSignal(BuildSignal(103, 3));
        gateway.AddSignal(BuildSignal(104, 4));

        await RunUntilLostAsync(gateway);

        Assert.Equal(expected, _published);
    }

    [Theory(DisplayName = "Пропущеного не дочитати: читачі дізнаються про втрату, а нові події йдуть далі")]
    [InlineData(200, true)]
    [InlineData(StartPosition, false)]
    public async Task RunAsync_WhenGapCannotBeFilled(int position, bool isTruncated)
    {
        long[] expected = [9];
        GroupChanges lost = BuildChanges(position, isTruncated, 5) with { IsTruncated = isTruncated };
        FakeGateway gateway = CreateGateway(lost);
        gateway.AddSignal(BuildSignal(200, 5));
        GatewaySignal next = BuildSignal(position + 1, 9);
        gateway.AddSignal(next);

        await RunUntilLostAsync(gateway);

        _publisher.Received(1).CloseReaders();
        Assert.Equal(expected, _published);
    }

    [Theory(DisplayName = "Telegram не віддає пропущеного: відмова — це втрата подій, а «зачекай» — ні")]
    [InlineData((int)GatewayFailure.Rejected, 1)]
    [InlineData((int)GatewayFailure.Flood, 0)]
    public async Task RunAsync_WhenChangesAreRefused(int failure, int expectedCloseCount)
    {
        GatewayException refusal = new((GatewayFailure)failure, NoticeCode.TelegramRefused);
        FakeGateway gateway = new()
        {
            SupergroupIds = [GroupId],
            StartPosition = StartPosition,
            ChangesFailure = refusal,
        };
        gateway.AddSignal(BuildSignal(200, 5));

        await RunUntilLostAsync(gateway);

        _publisher.Received(expectedCloseCount).CloseReaders();
    }

    [Fact(DisplayName = "Після перепідключення дочитуються події з останньої відомої позиції")]
    public async Task RunAsync_WhenReconnected()
    {
        long[] expected = [1, 2];
        FakeGateway first = CreateGateway();
        first.AddSignal(BuildSignal(101, 1));
        FakeGateway second = CreateGateway(BuildChanges(102, true, 2));

        await RunUntilLostAsync(first);
        await RunUntilLostAsync(second);

        GroupPosition requested = Assert.Single(second.RequestedPositions);
        Assert.Equal(101, requested.Value);
        Assert.Equal(expected, _published);
    }

    [Fact(DisplayName = "Чужа група не читається й у стрічку не потрапляє")]
    public async Task RunAsync_WhenGroupIsForeign()
    {
        FakeGateway gateway = CreateGateway();
        GatewaySignal foreign = BuildSignal(500, 1) with { GroupId = ForeignGroupId };
        GatewaySignal outdated = new() { Kind = GatewaySignalKind.GroupOutdated, GroupId = ForeignGroupId };
        gateway.AddSignal(foreign);
        gateway.AddSignal(outdated);

        await RunUntilLostAsync(gateway);

        Assert.Empty(_published);
        Assert.Empty(gateway.RequestedPositions);
    }

    private static FakeGateway CreateGateway(params GroupChanges[] changes)
    {
        return new()
        {
            SupergroupIds = [ForeignGroupId, GroupId],
            StartPosition = StartPosition,
            Changes = new(changes),
        };
    }

    private static GatewaySignal BuildSignal(int position, long messageId)
    {
        return new()
        {
            Kind = GatewaySignalKind.Changed,
            GroupId = GroupId,
            Position = position,
            PositionStep = 1,
            Events = [BuildEvent(messageId)],
        };
    }

    private static GroupChanges BuildChanges(int position, bool isFinal, params long[] messageIds)
    {
        IEnumerable<GroupEvent> events = messageIds.Select(BuildEvent);
        return new() { Events = [.. events], Position = position, IsFinal = isFinal, IsTruncated = false };
    }

    private static GroupEvent BuildEvent(long messageId) =>
        new() { Kind = GroupEventKind.Deleted, GroupId = GroupId, MessageId = messageId };

    private async Task RunUntilLostAsync(FakeGateway gateway)
    {
        GatewayException reason = new(GatewayFailure.Unavailable, NoticeCode.ConnectionLost);
        gateway.Fail(reason);
        GatewayException thrown = await Assert.ThrowsAsync<GatewayException>(
            () => _pump.RunAsync(gateway, CancellationToken.None).AsTask());
        Assert.Same(reason, thrown);
    }
}
