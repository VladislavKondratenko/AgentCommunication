using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Claims.History;
using AgentCommunication.Host.Features.Claims.Storage;
using AgentCommunication.Host.Features.Delivery.Inbox;
using AgentCommunication.Host.Tests.Features.Claims.Mocks;
using AgentCommunication.Host.Tests.Features.Delivery.Mocks;
using AgentCommunication.Protocol.Agents;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Delivery;

public sealed class TaskHolderTests : IAsyncLifetime
{
    private const string First = "first";
    private const string Second = "second";

    private readonly HostSandbox _sandbox = new();
    private readonly CancellationToken _token = CancellationToken.None;

    private GroupMessage? _task;

    public async Task InitializeAsync()
    {
        await _sandbox.ReadMissedAsync(_token);
        await _sandbox.OpenChannelAsync(First, _token);
        await _sandbox.OpenChannelAsync(Second, _token);
        GroupMessage task = _sandbox.Group.AddMessage(FakeGroup.ColleagueId, "#task Додай ці файли");
        _task = await _sandbox.PublishAsync(task);
    }

    public Task DisposeAsync()
    {
        _sandbox.Dispose();
        return Task.CompletedTask;
    }

    [Theory(DisplayName = "Другу відповідь після прочитаної першої отримує той самий чат, хоч би хто з них узяв задачу")]
    [InlineData(First, Second)]
    [InlineData(Second, First)]
    public async Task Answer_WhenPreviousIsRead(string holder, string other)
    {
        await PublishAnswerAsync("додай");
        await _sandbox.OpenChatAsync(holder, _token);

        GroupMessage answer = await PublishAnswerAsync("у теку web");
        IReadOnlyList<InboxMessage> early = await _sandbox.OpenChatAsync(other, _token);
        await _sandbox.SendSignalsAsync(_token);
        IReadOnlyList<InboxMessage> late = await _sandbox.OpenChatAsync(other, _token);
        IReadOnlyList<InboxMessage> received = await _sandbox.OpenChatAsync(holder, _token);

        InboxMessage message = Assert.Single(received);
        Assert.Empty(early);
        Assert.Empty(late);
        Assert.Equal(answer, message.Message);
    }

    [Fact(DisplayName = "Чат, що прочитав першу відповідь, закрито: другу отримує інший")]
    public async Task Answer_WhenHolderIsClosed()
    {
        await PublishAnswerAsync("додай");
        await _sandbox.OpenChatAsync(First, _token);
        await _sandbox.CloseChatAsync(First, _token);

        GroupMessage answer = await PublishAnswerAsync("у теку web");
        await _sandbox.SendSignalsAsync(_token);
        IReadOnlyList<InboxMessage> received = await _sandbox.OpenChatAsync(Second, _token);

        InboxMessage message = Assert.Single(received);
        Assert.Equal(answer, message.Message);
    }

    [Fact(DisplayName = "Хто прочитав відповідь, пам'ятає і файл стану, а повторне прочитання лише оновлює запис")]
    public async Task Read_WhenRepeated()
    {
        await PublishAnswerAsync("додай");
        await _sandbox.OpenChatAsync(First, _token);
        await PublishAnswerAsync("у теку web");
        await _sandbox.OpenChatAsync(First, _token);

        _sandbox.ReopenServices();
        DeliveryState state = GetState();

        TaskHolder holder = Assert.Single(state.TaskHolders);
        Assert.Equal(First, holder.SessionId);
        Assert.Equal(_task?.Id, holder.TaskId);
        Assert.Equal(FakeGroup.GroupId, holder.GroupId);
    }

    [Theory(DisplayName = "Запис забувається за вікном історії або разом із групою, а без змін стан той самий")]
    [InlineData(0, FakeGroup.GroupId, true)]
    [InlineData(1, FakeGroup.GroupId, false)]
    [InlineData(0, FakeGroup.OtherGroupId, false)]
    public void RemoveObsolete_WhenHolderVaries(int extraSeconds, long keptGroupId, bool isKept)
    {
        TaskHolder holder = new()
        {
            GroupId = FakeGroup.GroupId,
            TaskId = 1,
            SessionId = First,
            ReadAt = _sandbox.Clock.GetUtcNow(),
        };
        DeliveryState state = new() { TaskHolders = [holder] };
        TimeSpan age = HistoryWindow.Length + TimeSpan.FromSeconds(extraSeconds);
        ILetterCleaner cleaner = _sandbox.GetService<ILetterCleaner>();
        _sandbox.AdvanceTime(age);

        DeliveryState cleaned = cleaner.RemoveObsolete(state, [keptGroupId]);

        bool isSame = ReferenceEquals(state, cleaned);
        Assert.Equal(isKept, isSame);
        Assert.Equal(isKept, cleaned.TaskHolders.Contains(holder));
    }

    private DeliveryState GetState()
    {
        return _sandbox.GetService<IStateStore<DeliveryState>>().GetState();
    }

    private ValueTask<GroupMessage> PublishAnswerAsync(string text)
    {
        GroupMessage answer = _sandbox.Group.AddReply(FakeGroup.OwnerId, text, _task?.Id);
        return _sandbox.PublishAsync(answer);
    }
}
