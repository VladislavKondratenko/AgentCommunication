using AgentCommunication.Domain.Errors;
using AgentCommunication.Domain.Messages;
using AgentCommunication.Telegram.Connection;
using AgentCommunication.Telegram.Gateway;
using AgentCommunication.Telegram.Messaging;
using NSubstitute;
using Xunit;

namespace AgentCommunication.Telegram.Tests.Messaging;

public sealed class GroupMessengerTests
{
    private const long GroupId = -1000000000042;
    private const int PageSize = 100;

    private static readonly DateTimeOffset Since = new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly ITelegramGateway _gateway = Substitute.For<ITelegramGateway>();
    private readonly IGroupWhitelist _whitelist = Substitute.For<IGroupWhitelist>();
    private readonly GroupMessenger _messenger;

    public GroupMessengerTests()
    {
        GatewayHolder holder = new();
        holder.SetCurrent(_gateway);
        _messenger = new(holder, _whitelist, new HistoryReader(), Substitute.For<IMessageSender>());
    }

    [Fact(DisplayName = "Історія читається сторінками до межі часу, а результат — за зростанням id")]
    public async Task ReadHistoryAsync_WhenSeveralPages()
    {
        long[] expectedIds = [3, 4, 5, 6];
        _whitelist.IsAllowed(GroupId).Returns(true);
        SetPage(0, (5, 2), (6, 3));
        SetPage(5, (3, 0), (4, 1));
        SetPage(3, (1, -2), (2, -1));

        IReadOnlyList<GroupMessage> messages = await ReadAsync();

        IEnumerable<long> ids = messages.Select(x => x.Id);
        Assert.Equal(expectedIds, ids);
        await _gateway.Received(3).ReadHistoryPageAsync(Arg.Any<HistoryPageQuery>(), Arg.Any<CancellationToken>());
    }

    [Fact(DisplayName = "Група поза білим списком не читається")]
    public async Task ReadHistoryAsync_WhenGroupIsNotAllowed()
    {
        DomainException exception = await Assert.ThrowsAsync<DomainException>(ReadAsync);

        Assert.Equal(ErrorCode.GroupNotAllowed, exception.Code);
        await _gateway.DidNotReceiveWithAnyArgs().ReadHistoryPageAsync(Arg.Any<HistoryPageQuery>(), default);
    }

    private static GroupMessage BuildMessage((long Id, int DaysAfterStart) source)
    {
        return new()
        {
            GroupId = GroupId,
            Id = source.Id,
            AuthorId = 1,
            AuthorName = "Olena",
            Text = "text",
            SentAt = Since.AddDays(source.DaysAfterStart),
        };
    }

    private Task<IReadOnlyList<GroupMessage>> ReadAsync()
    {
        HistoryQuery query = new() { GroupId = GroupId, Since = Since };
        return _messenger.ReadHistoryAsync(query, CancellationToken.None).AsTask();
    }

    private void SetPage(
        long beforeId, (long Id, int DaysAfterStart) olderSource, (long Id, int DaysAfterStart) newerSource)
    {
        GroupMessage older = BuildMessage(olderSource);
        GroupMessage newer = BuildMessage(newerSource);
        HistoryPage page = new()
        {
            Messages = [older, newer],
            NewestId = newer.Id,
            OldestId = older.Id,
            OldestAt = older.SentAt,
        };
        HistoryPageQuery query = new() { GroupId = GroupId, BeforeId = beforeId, Limit = PageSize };
        _gateway.ReadHistoryPageAsync(query, Arg.Any<CancellationToken>()).Returns(page);
    }
}
