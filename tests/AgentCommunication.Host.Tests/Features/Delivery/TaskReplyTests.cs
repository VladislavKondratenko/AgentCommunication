using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Tests.Features.Claims.Mocks;
using AgentCommunication.Host.Tests.Features.Delivery.Mocks;
using AgentCommunication.Protocol.Agents;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Delivery;

public sealed class TaskReplyTests : IAsyncLifetime
{
    private const string Author = "chat-1";
    private const string Other = "chat-2";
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

    [Fact(DisplayName = "Задачу у відповідь на заявку отримує її автор, якщо досяжний, хоча інший звертався пізніше")]
    public async Task Task_WhenAuthorIsReachable()
    {
        SubmitClaimResult claim = await _sandbox.SubmitAsync(Author, "src", _token);
        await _sandbox.OpenChatAsync(Author, _token);
        _sandbox.AdvanceTime(TimeSpan.FromHours(1));
        await _sandbox.OpenChatAsync(Other, _token);

        GroupMessage task = await PublishReplyAsync(claim.ClaimId);
        await _sandbox.SendSignalsAsync(_token);
        IReadOnlyList<InboxMessage> other = await _sandbox.OpenChatAsync(Other, _token);
        IReadOnlyList<InboxMessage> received = await _sandbox.OpenChatAsync(Author, _token);

        InboxMessage message = Assert.Single(received);
        Assert.Equal(InboxMessageKind.Task, message.Kind);
        Assert.Equal(task, message.Message);
        Assert.Empty(other);
    }

    [Fact(DisplayName = "Автор заявки недосяжний: задача в загальній черзі, її забирає перший, хто звернеться")]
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

    private async ValueTask<GroupMessage> PublishReplyAsync(long claimId)
    {
        GroupMessage task = _sandbox.Group.AddReply(FakeGroup.OwnerId, TaskText, claimId);
        await _sandbox.PublishAsync(task, _token);
        return task;
    }
}
