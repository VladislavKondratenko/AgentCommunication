using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Claims;
using AgentCommunication.Host.Features.Delivery.Inbox;
using AgentCommunication.Host.Tests.Features.Claims.Mocks;
using AgentCommunication.Protocol.Agents;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Delivery;

public sealed class TaskReplyTests : IAsyncLifetime
{
    private const string Author = "chat-1";
    private const string Other = "chat-2";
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

    [Fact(DisplayName = "Задачу у відповідь на заявку отримує її автор, якщо чекає, хоча інший звертався пізніше")]
    public async Task Task_WhenAuthorWaits()
    {
        SubmitClaimResult claim = await _sandbox.SubmitAsync(Author, "src", _token);
        Task<IReadOnlyList<InboxMessage>> author = WaitAsync(Author);
        _sandbox.AdvanceTime(TimeSpan.FromHours(1));
        Task<IReadOnlyList<InboxMessage>> other = WaitAsync(Other);

        GroupMessage task = await PublishReplyAsync(claim.ClaimId);
        IReadOnlyList<InboxMessage> received = await author.WaitAsync(Timeout);

        InboxMessage message = Assert.Single(received);
        Assert.Equal(InboxMessageKind.Task, message.Kind);
        Assert.Equal(task, message.Message);
        Assert.False(other.IsCompleted);
    }

    [Fact(DisplayName = "Автор заявки не чекає: задача в загальній черзі, її забирає перший, хто звернеться")]
    public async Task Task_WhenAuthorIsAway()
    {
        SubmitClaimResult claim = await _sandbox.SubmitAsync(Author, "src", _token);
        await PublishReplyAsync(claim.ClaimId);

        IReadOnlyList<InboxMessage> other = await _sandbox.ReadAsync(Other, _token);
        IReadOnlyList<InboxMessage> author = await _sandbox.ReadAsync(Author, _token);

        InboxMessage message = Assert.Single(other);
        Assert.Equal(InboxMessageKind.Task, message.Kind);
        Assert.Empty(author);
    }

    private Task<IReadOnlyList<InboxMessage>> WaitAsync(string sessionId)
    {
        IChatInbox inbox = _sandbox.GetService<IChatInbox>();
        AgentChat chat = new() { SessionId = sessionId, GroupId = FakeGroup.GroupId };
        return inbox.WaitAsync(chat, _token).AsTask();
    }

    private async ValueTask<GroupMessage> PublishReplyAsync(long claimId)
    {
        GroupMessage task = _sandbox.Group.AddReply(FakeGroup.OwnerId, TaskText, claimId);
        await _sandbox.PublishAsync(task, _token);
        return task;
    }
}
