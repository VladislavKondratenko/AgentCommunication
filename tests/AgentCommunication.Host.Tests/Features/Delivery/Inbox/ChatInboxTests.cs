using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Claims;
using AgentCommunication.Host.Features.Claims.Dialog;
using AgentCommunication.Host.Features.Claims.Storage;
using AgentCommunication.Host.Features.Delivery.Inbox;
using AgentCommunication.Host.Tests.Features.Claims.Mocks;
using AgentCommunication.Protocol.Agents;
using NSubstitute;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Delivery.Inbox;

public sealed class ChatInboxTests : IAsyncLifetime
{
    private readonly HostSandbox _sandbox = new();
    private readonly CancellationToken _token = CancellationToken.None;
    private readonly AgentChat _chat = new() { SessionId = "chat", GroupId = FakeGroup.GroupId };

    public async Task InitializeAsync()
    {
        await _sandbox.ReadMissedAsync(_token);
    }

    public Task DisposeAsync()
    {
        _sandbox.Dispose();
        return Task.CompletedTask;
    }

    [Fact(DisplayName = "Читання, скасоване в мить, коли лист уже забрано, повертає його до скриньки")]
    public async Task Read_WhenCanceledAfterTaking()
    {
        using CancellationTokenSource cancellation = new();
        IDeliveryPlanner planner = _sandbox.GetService<IDeliveryPlanner>();
        IDeliveryPlanner cancelingPlanner = Substitute.For<IDeliveryPlanner>();
        cancelingPlanner.RegisterChat(Arg.Any<DeliveryState>(), _chat).Returns(call => call.Arg<DeliveryState>());
        cancelingPlanner.FindLetters(Arg.Any<DeliveryState>(), _chat).Returns(call =>
        {
            cancellation.Cancel();
            return planner.FindLetters(call.Arg<DeliveryState>(), _chat);
        });
        ILetterCleaner cleaner = _sandbox.GetService<ILetterCleaner>();
        IStateStore<DeliveryState> store = _sandbox.GetService<IStateStore<DeliveryState>>();
        ChatInbox cancelingInbox = new(
            store,
            cancelingPlanner,
            cleaner,
            _sandbox.GetService<IReachableChats>(),
            _sandbox.GetService<IOrchestratorAppointer>(),
            _sandbox.GetService<IDialogLimiter>(),
            _sandbox.GetService<IAlbumFinder>());
        GroupMessage task = await PublishTaskAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => cancelingInbox.ReadAsync(_chat, cancellation.Token).AsTask());
        IReadOnlyList<InboxMessage> received = await _sandbox.GetService<IChatInbox>().ReadAsync(_chat, _token);

        InboxMessage message = Assert.Single(received);
        Assert.Equal(task, message.Message);
    }

    [Fact(DisplayName = "Новий лист і прочитаний лист сповіщають фоновий цикл, а порожнє читання — ні")]
    public async Task Read_PublishesChange()
    {
        IReachableChats reachableChats = _sandbox.GetService<IReachableChats>();
        IChatInbox inbox = _sandbox.GetService<IChatInbox>();

        Task arrival = reachableChats.GetNextChange();
        await PublishTaskAsync();
        Task reading = reachableChats.GetNextChange();
        await inbox.ReadAsync(_chat, _token);
        Task emptyReading = reachableChats.GetNextChange();
        await inbox.ReadAsync(_chat, _token);

        Assert.True(arrival.IsCompleted);
        Assert.True(reading.IsCompleted);
        Assert.False(emptyReading.IsCompleted);
    }

    private async ValueTask<GroupMessage> PublishTaskAsync()
    {
        GroupMessage task = _sandbox.Group.AddMessage(FakeGroup.OwnerId, "#задача Полагодити вхід");
        await _sandbox.PublishAsync(task, _token);
        return task;
    }
}
