using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Claims.History;
using AgentCommunication.Host.Features.Claims.Storage;
using AgentCommunication.Host.Features.Delivery.Inbox;
using AgentCommunication.Host.Tests.Features.Claims.Mocks;
using AgentCommunication.Protocol.Agents;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Delivery;

public sealed class ProjectChangeTests : IAsyncLifetime
{
    private const string Chat = "chat-1";
    private const string TaskText = "#задача Полагодити вхід";

    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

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

    [Fact(DisplayName = "Групу проєкту змінили: очікування переходить на нову й отримує її задачу")]
    public async Task Wait_WhenGroupChanges()
    {
        Task<IReadOnlyList<InboxMessage>> waiting = WaitAsync();
        _sandbox.SetProjects(FakeGroup.OtherGroupId);
        await _sandbox.ReadMissedAsync(_token);
        GroupMessage task = _sandbox.Group.AddToOtherGroup(FakeGroup.OwnerId, TaskText);

        await _sandbox.PublishAsync(task, _token);
        IReadOnlyList<InboxMessage> received = await waiting.WaitAsync(Timeout);

        InboxMessage message = Assert.Single(received);
        Assert.Equal(task, message.Message);
    }

    [Fact(DisplayName = "Проєкт прибрали: очікування завершується порожнім результатом")]
    public async Task Wait_WhenProjectIsRemoved()
    {
        Task<IReadOnlyList<InboxMessage>> waiting = WaitAsync();
        _sandbox.SetProjects();

        await _sandbox.ReadMissedAsync(_token);
        IReadOnlyList<InboxMessage> received = await waiting.WaitAsync(Timeout);

        Assert.Empty(received);
    }

    private Task<IReadOnlyList<InboxMessage>> WaitAsync()
    {
        AgentSession session = HostSandbox.BuildSession(Chat);
        return _sandbox.Agents.WaitMessagesAsync(session, _token).AsTask();
    }

    private async ValueTask<GroupMessage> PublishTaskAsync()
    {
        GroupMessage task = _sandbox.Group.AddMessage(FakeGroup.OwnerId, TaskText);
        await _sandbox.PublishAsync(task, _token);
        return task;
    }
}
