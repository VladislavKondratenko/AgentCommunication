using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Delivery.Inbox;
using AgentCommunication.Host.Features.Delivery.Wake;
using AgentCommunication.Host.Tests.Features.Claims.Mocks;
using AgentCommunication.Host.Tests.Features.Delivery.Mocks;
using AgentCommunication.Protocol.Agents;
using Microsoft.Extensions.Logging;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Delivery.Wake;

public sealed class ChannelFailureTests : IAsyncLifetime
{
    private const string Chat = "chat-1";
    private const string OtherChat = "chat-2";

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

    [Fact(DisplayName = "Чат закрито: після другого невдалого сигналу задачу отримує інший, у журналі — без помилок")]
    public async Task Wake_WhenChatIsClosed()
    {
        await _sandbox.OpenChatAsync(OtherChat, _token);
        _sandbox.AdvanceTime(TimeSpan.FromMinutes(1));
        await _sandbox.OpenChatAsync(Chat, _token);
        _sandbox.Messenger.ClosedAddresses.Add(Chat);
        await PublishTaskAsync();
        Task change = _sandbox.GetService<IReachableChats>().GetNextChange();

        await _sandbox.SendSignalsAsync(_token);
        bool isPublishedEarly = change.IsCompleted;
        await _sandbox.SendSignalsAsync(_token);
        bool isPublished = change.IsCompleted;
        await _sandbox.SendSignalsAsync(_token);

        SentSignal signal = Assert.Single(_sandbox.Messenger.Sent);
        Assert.Equal(OtherChat, signal.Address);
        Assert.False(isPublishedEarly);
        Assert.True(isPublished);
        Assert.All(_sandbox.Log.Levels, x => Assert.Equal(LogLevel.Debug, x));
    }

    [Fact(DisplayName = "Один невдалий сигнал не від'єднує чат, а повторюється з наступним проходом")]
    public async Task Wake_WhenSignalFailsOnce()
    {
        await _sandbox.OpenChatAsync(Chat, _token);
        GroupMessage task = await PublishTaskAsync();
        _sandbox.Messenger.ClosedAddresses.Add(Chat);
        await _sandbox.SendSignalsAsync(_token);
        _sandbox.Messenger.ClosedAddresses.Clear();

        await _sandbox.SendSignalsAsync(_token);

        SentSignal signal = Assert.Single(_sandbox.Messenger.Sent);
        Assert.Contains($"(повідомлення {task.Id})", signal.Text, StringComparison.Ordinal);
    }

    [Fact(DisplayName = "Перевірка каналів прибирає лише чати, закриті двічі поспіль, і нічого не пише")]
    public async Task RemoveClosedChats_KeepsOpenChats()
    {
        IReachableChats reachableChats = _sandbox.GetService<IReachableChats>();
        await _sandbox.OpenChatAsync(Chat, _token);
        await _sandbox.OpenChatAsync(OtherChat, _token);
        _sandbox.Messenger.ClosedAddresses.Add(Chat);

        await _sandbox.GetService<IChatWaker>().RemoveClosedChatsAsync(_token);
        int countAfterFirst = reachableChats.GetAll().Count;
        await _sandbox.GetService<IChatWaker>().RemoveClosedChatsAsync(_token);

        ReachableChat remaining = Assert.Single(reachableChats.GetAll());
        Assert.Equal(2, countAfterFirst);
        Assert.Equal(OtherChat, remaining.Chat.SessionId);
        Assert.Empty(_sandbox.Messenger.Sent);
    }

    private async ValueTask<GroupMessage> PublishTaskAsync()
    {
        GroupMessage task = _sandbox.Group.AddMessage(FakeGroup.OwnerId, "#задача Полагодити вхід");
        await _sandbox.PublishAsync(task, _token);
        return task;
    }
}
