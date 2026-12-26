using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Claims.History;
using AgentCommunication.Host.Features.Claims.Storage;
using AgentCommunication.Host.Features.Delivery.Inbox;
using AgentCommunication.Host.Tests.Features.Claims.Mocks;
using AgentCommunication.Host.Tests.Features.Delivery.Mocks;
using AgentCommunication.Protocol.Agents;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Delivery;

public sealed class ProjectChangeTests : IAsyncLifetime
{
    private const string Chat = "chat-1";
    private const string TaskText = "#задача Полагодити вхід";

    private readonly HostSandbox _sandbox = new();
    private readonly CancellationToken _token = CancellationToken.None;

    public async Task InitializeAsync()
    {
        await _sandbox.ReadMissedAsync(_token);
    }

    public Task DisposeAsync()
    {
        _sandbox.Dispose();
        return Task.CompletedTask;
    }

    [Fact(DisplayName = "Непрочитаний лист, старший за вікно історії, зникає")]
    public async Task Refresh_WhenLetterIsOld()
    {
        TimeSpan absence = HistoryWindow.Length + TimeSpan.FromMinutes(1);
        await PublishTaskAsync();
        _sandbox.AdvanceTime(absence);

        await _sandbox.ReadMissedAsync(_token);
        IReadOnlyList<InboxMessage> received = await _sandbox.ReadAsync(Chat, _token);

        Assert.Empty(received);
    }

    [Theory(DisplayName = "Прибраний проєкт не лишає листів, чатів і позицій, навіть без зв'язку з Telegram")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Refresh_WhenProjectIsRemoved(bool isConnected)
    {
        await _sandbox.ReadAsync(Chat, _token);
        await PublishTaskAsync();
        _sandbox.SetConnected(isConnected);
        _sandbox.SetProjects();

        await _sandbox.ReadMissedAsync(_token);
        DeliveryState state = _sandbox.GetService<IStateStore<DeliveryState>>().GetState();

        Assert.Empty(state.Letters);
        Assert.Empty(state.Chats);
        Assert.Empty(state.Positions);
    }

    [Fact(DisplayName = "Повторно доданий проєкт не отримує задач за час відсутності, а нові — отримує")]
    public async Task Refresh_WhenProjectIsAddedAgain()
    {
        _sandbox.SetProjects();
        await _sandbox.ReadMissedAsync(_token);
        _sandbox.Group.AddMessage(FakeGroup.OwnerId, TaskText);
        _sandbox.SetProjects(FakeGroup.GroupId);
        await _sandbox.ReadMissedAsync(_token);
        GroupMessage fresh = await PublishTaskAsync();

        IReadOnlyList<InboxMessage> received = await _sandbox.ReadAsync(Chat, _token);

        InboxMessage message = Assert.Single(received);
        Assert.Equal(fresh, message.Message);
    }

    [Fact(DisplayName = "Групу проєкту змінили: у старій чат уже не рахується, а після звернення отримує сигнал про задачу нової")]
    public async Task Wake_WhenGroupChanges()
    {
        IReachableChats reachableChats = _sandbox.GetService<IReachableChats>();
        await _sandbox.OpenChatAsync(Chat, _token);
        _sandbox.SetProjects(FakeGroup.OtherGroupId);
        await _sandbox.ReadMissedAsync(_token);
        await _sandbox.OpenChatAsync(Chat, _token);
        GroupMessage task = _sandbox.Group.AddToOtherGroup(FakeGroup.OwnerId, TaskText);

        await _sandbox.PublishAsync(task, _token);
        await _sandbox.SendSignalsAsync(_token);
        IReadOnlyList<InboxMessage> received = await _sandbox.OpenChatAsync(Chat, _token);

        int oldGroupCount = reachableChats.CountChats(FakeGroup.GroupId);
        InboxMessage message = Assert.Single(received);
        Assert.Equal(task, message.Message);
        Assert.Single(_sandbox.Messenger.Sent);
        Assert.Equal(0, oldGroupCount);
    }

    [Fact(DisplayName = "Проєкт прибрали: канали його чатів забуто")]
    public async Task Wake_WhenProjectIsRemoved()
    {
        await _sandbox.OpenChatAsync(Chat, _token);
        _sandbox.SetProjects();

        await _sandbox.ReadMissedAsync(_token);
        IReadOnlyList<ReachableChat> remaining = _sandbox.GetService<IReachableChats>().GetAll();

        Assert.Empty(remaining);
    }

    [Fact(DisplayName = "Після оновлення проєкту вже немає: відновлені чати його групи зникають, решта лишається")]
    public async Task Refresh_WhenRestoredChatHasNoProject()
    {
        DateTimeOffset seenAt = _sandbox.Clock.GetUtcNow();
        ReachableChat kept = ReachableChatExample.Build("kept", seenAt);
        ReachableChat template = ReachableChatExample.Build("removed", seenAt);
        ReachableChat removed = template with { Chat = template.Chat with { GroupId = FakeGroup.OtherGroupId } };
        IReachableChats reachableChats = _sandbox.GetService<IReachableChats>();
        reachableChats.RestoreChats([kept, removed]);
        const int expectedCount = 2;
        int restoredCount = reachableChats.GetAll().Count;

        await _sandbox.ReadMissedAsync(_token);

        ReachableChat remaining = Assert.Single(reachableChats.GetAll());
        Assert.Equal(expectedCount, restoredCount);
        Assert.Equal(kept, remaining);
    }

    private async ValueTask<GroupMessage> PublishTaskAsync()
    {
        GroupMessage task = _sandbox.Group.AddMessage(FakeGroup.OwnerId, TaskText);
        await _sandbox.PublishAsync(task, _token);
        return task;
    }
}
