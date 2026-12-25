using AgentCommunication.Domain.Connection;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Claims.History;
using AgentCommunication.Host.Tests.Features.Claims.Mocks;
using AgentCommunication.Telegram;
using NSubstitute;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Claims.History;

public sealed class GroupHistoryTests
{
    private readonly IGroupMessenger _messenger = Substitute.For<IGroupMessenger>();
    private readonly ITelegramConnection _connection = Substitute.For<ITelegramConnection>();
    private readonly CancellationToken _token = CancellationToken.None;
    private readonly GroupHistory _history;

    public GroupHistoryTests()
    {
        ConnectionStatus connected = new() { State = ConnectionState.Connected };
        _connection.Status.Returns(connected);
        _history = new(_messenger, _connection, TimeProvider.System);
    }

    [Fact(DisplayName = "Подія, що прийшла під час читання історії, не губиться")]
    public async Task Apply_WhenHistoryIsBeingRead()
    {
        TaskCompletionSource<IReadOnlyList<GroupMessage>> reading = new();
        GroupMessage message = BuildMessage();
        GroupEvent deletion = new()
        {
            Kind = GroupEventKind.Deleted,
            GroupId = message.GroupId,
            MessageId = message.Id,
        };
        _messenger.ReadHistoryAsync(Arg.Any<HistoryQuery>(), _token)
            .Returns(new ValueTask<IReadOnlyList<GroupMessage>>(reading.Task));

        Task fetching = _history.FetchMessagesAsync(message.GroupId, _token).AsTask();
        Task applying = _history.ApplyAsync(deletion, _token).AsTask();
        reading.SetResult([message]);
        await Task.WhenAll(fetching, applying);

        IReadOnlyList<GroupMessage> messages = await _history.GetMessagesAsync(message.GroupId, _token);
        Assert.Empty(messages);
    }

    [Fact(DisplayName = "Запізніла стара редакція не замінює новішої")]
    public async Task Add_WhenVersionIsOutdated()
    {
        GroupMessage original = BuildMessage();
        GroupMessage edited = original with { Text = "edited", EditedAt = original.SentAt };
        _messenger.ReadHistoryAsync(Arg.Any<HistoryQuery>(), _token).Returns([edited]);
        await _history.FetchMessagesAsync(original.GroupId, _token);

        await _history.AddAsync(original, _token);
        IReadOnlyList<GroupMessage> messages = await _history.GetMessagesAsync(original.GroupId, _token);

        Assert.Equal([edited], messages);
    }

    [Fact(DisplayName = "Без з'єднання історія перечитується, а не береться з пам'яті")]
    public async Task GetMessages_WhenDisconnected()
    {
        const int expectedReadCount = 2;
        ConnectionStatus disconnected = new() { State = ConnectionState.Connecting };
        _messenger.ReadHistoryAsync(Arg.Any<HistoryQuery>(), _token).Returns([]);
        await _history.FetchMessagesAsync(FakeGroup.GroupId, _token);
        _connection.Status.Returns(disconnected);

        await _history.GetMessagesAsync(FakeGroup.GroupId, _token);

        await _messenger.Received(expectedReadCount).ReadHistoryAsync(Arg.Any<HistoryQuery>(), _token);
    }

    [Fact(DisplayName = "Прочитане, під час якого зв'язок переривався, повним не вважається")]
    public async Task Fetch_WhenResetDuringReading()
    {
        TaskCompletionSource<IReadOnlyList<GroupMessage>> reading = new();
        _messenger.ReadHistoryAsync(Arg.Any<HistoryQuery>(), _token)
            .Returns(new ValueTask<IReadOnlyList<GroupMessage>>(reading.Task));

        Task fetching = _history.FetchMessagesAsync(FakeGroup.GroupId, _token).AsTask();
        _history.Reset();
        reading.SetResult([]);
        await fetching;

        DomainException exception = Assert.Throws<DomainException>(() => _history.GetLoadedMessages(FakeGroup.GroupId));
        Assert.Equal(ErrorCode.NotConnected, exception.Code);
    }

    private static GroupMessage BuildMessage()
    {
        FakeGroup group = new(TimeProvider.System);
        return group.AddMessage(FakeGroup.ColleagueId, "text");
    }
}
