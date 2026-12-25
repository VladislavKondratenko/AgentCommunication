using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Claims;
using AgentCommunication.Host.Features.Claims.Storage;
using AgentCommunication.Host.Features.Delivery.Inbox;
using AgentCommunication.Host.Tests.Features.Claims.Mocks;
using AgentCommunication.Protocol.Agents;
using NSubstitute;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Delivery.Inbox;

public sealed class ChatInboxTests : IAsyncLifetime
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    private readonly HostSandbox _sandbox = new();
    private readonly CancellationToken _token = CancellationToken.None;
    private readonly AgentChat _chat = BuildChat("waiting");
    private readonly AgentChat _otherChat = BuildChat("other");

    public async Task InitializeAsync()
    {
        await _sandbox.ReadMissedAsync(_token);
    }

    public Task DisposeAsync()
    {
        _sandbox.Dispose();
        return Task.CompletedTask;
    }

    [Fact(DisplayName = "Той, хто чекає, прокидається із задачею, навіть якщо інший чат звертався пізніше")]
    public async Task Wait_WhenTaskArrives()
    {
        IChatInbox inbox = _sandbox.GetService<IChatInbox>();
        Task<IReadOnlyList<InboxMessage>> waiting = inbox.WaitAsync(_chat, _token).AsTask();
        _sandbox.AdvanceTime(TimeSpan.FromHours(1));
        await inbox.RegisterChatAsync(_otherChat, _token);
        bool wasCompleted = waiting.IsCompleted;

        GroupMessage task = await PublishTaskAsync();
        IReadOnlyList<InboxMessage> received = await waiting.WaitAsync(Timeout);

        InboxMessage message = Assert.Single(received);
        Assert.False(wasCompleted);
        Assert.Equal(task, message.Message);
    }

    [Fact(DisplayName = "Скасоване очікування завершується скасуванням, а пізніша задача не губиться")]
    public async Task Wait_WhenCanceled()
    {
        using CancellationTokenSource cancellation = new();
        IChatInbox inbox = _sandbox.GetService<IChatInbox>();
        Task<IReadOnlyList<InboxMessage>> waiting = inbox.WaitAsync(_chat, cancellation.Token).AsTask();

        await cancellation.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => waiting.WaitAsync(Timeout));
        await PublishTaskAsync();
        IReadOnlyList<InboxMessage> received = await inbox.ReadAsync(_chat, _token);

        bool isWaiting = _sandbox.GetService<IWaitingRoom>().IsWaiting(_chat);
        Assert.Single(received);
        Assert.False(isWaiting);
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
        ChatInbox cancelingInbox = new(store, cancelingPlanner, cleaner, _sandbox.GetService<IWaitingRoom>());
        GroupMessage task = await PublishTaskAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => cancelingInbox.ReadAsync(_chat, cancellation.Token).AsTask());
        IReadOnlyList<InboxMessage> received = await _sandbox.GetService<IChatInbox>().ReadAsync(_chat, _token);

        InboxMessage message = Assert.Single(received);
        Assert.Equal(task, message.Message);
    }

    [Fact(DisplayName = "Дві задачі поспіль дістаються двом чатам, що чекають")]
    public async Task Wait_WhenTwoChatsWait()
    {
        IChatInbox inbox = _sandbox.GetService<IChatInbox>();
        Task<IReadOnlyList<InboxMessage>> first = inbox.WaitAsync(_chat, _token).AsTask();
        Task<IReadOnlyList<InboxMessage>> second = inbox.WaitAsync(_otherChat, _token).AsTask();

        _sandbox.Group.AddMessage(FakeGroup.OwnerId, "#задача Перша");
        _sandbox.Group.AddMessage(FakeGroup.OwnerId, "#задача Друга");
        await _sandbox.RestoreConnectionAsync(_token);
        IReadOnlyList<InboxMessage>[] received = await Task.WhenAll(first, second).WaitAsync(Timeout);

        Assert.All(received, x => Assert.Single(x));
    }

    [Fact(DisplayName = "Чат перестав чекати, не прочитавши своєї задачі: її отримує інший, що чекає")]
    public async Task Wait_WhenRecipientLeaves()
    {
        IWaitingRoom room = _sandbox.GetService<IWaitingRoom>();
        IChatInbox inbox = _sandbox.GetService<IChatInbox>();
        WaitingSeat leaving = new() { Chat = _chat };
        room.Add(leaving);
        await PublishTaskAfterRegistrationAsync(inbox);
        Task<IReadOnlyList<InboxMessage>> waiting = inbox.WaitAsync(_otherChat, _token).AsTask();
        IReadOnlyList<InboxMessage> early = await inbox.ReadAsync(_otherChat, _token);

        room.Remove(leaving);
        IReadOnlyList<InboxMessage> received = await waiting.WaitAsync(Timeout);

        Assert.Empty(early);
        Assert.Single(received);
    }

    private static AgentChat BuildChat(string sessionId)
    {
        return new() { SessionId = sessionId, GroupId = FakeGroup.GroupId };
    }

    private async ValueTask PublishTaskAfterRegistrationAsync(IChatInbox inbox)
    {
        await inbox.RegisterChatAsync(_chat, _token);
        await PublishTaskAsync();
    }

    private async ValueTask<GroupMessage> PublishTaskAsync()
    {
        GroupMessage task = _sandbox.Group.AddMessage(FakeGroup.OwnerId, "#задача Полагодити вхід");
        await _sandbox.PublishAsync(task, _token);
        return task;
    }
}
