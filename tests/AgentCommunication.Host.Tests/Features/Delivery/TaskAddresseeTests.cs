using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Tests.Features.Claims.Mocks;
using AgentCommunication.Host.Tests.Features.Delivery.Mocks;
using AgentCommunication.Protocol.Agents;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Delivery;

public sealed class TaskAddresseeTests : IAsyncLifetime
{
    private const string Chat = "chat";
    private const string TaskText = "#task @olia Полагодити вхід";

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

    [Theory(DisplayName = "Задачу, адресовану лише іншим, агент не отримує, хоч би хто її написав (X57)")]
    [InlineData(FakeGroup.OwnerId, false)]
    [InlineData(FakeGroup.ColleagueId, false)]
    [InlineData(FakeGroup.OwnerId, true)]
    [InlineData(FakeGroup.ColleagueId, true)]
    public async Task Task_WhenAddresseeIsOther(long authorId, bool isReply)
    {
        SubmitClaimResult claim = await _sandbox.SubmitAsync(Chat, "src", _token);
        await _sandbox.SetOrchestratorAsync(Chat, _token);
        long? replyToId = isReply ? claim.ClaimId : null;

        await PublishTaskAsync(authorId, MessageAddressee.Other, replyToId);
        await _sandbox.SendSignalsAsync(_token);
        IReadOnlyList<InboxMessage> received = await _sandbox.OpenChatAsync(Chat, _token);

        Assert.Empty(_sandbox.Messenger.Sent);
        Assert.Empty(received);
    }

    [Theory(DisplayName = "Задача власникові приходить; чужа при цьому чату не будить, доки власник не погодиться (X57)")]
    [InlineData(FakeGroup.OwnerId, 1)]
    [InlineData(FakeGroup.ColleagueId, 0)]
    public async Task Task_WhenAddresseeIsOwner(long authorId, int expectedSignalCount)
    {
        await _sandbox.OpenChannelAsync(Chat, _token);

        GroupMessage task = await PublishTaskAsync(authorId, MessageAddressee.Owner, null);
        await _sandbox.SendSignalsAsync(_token);
        IReadOnlyList<InboxMessage> received = await _sandbox.OpenChatAsync(Chat, _token);

        InboxMessage message = Assert.Single(received);
        Assert.Equal(InboxMessageKind.Task, message.Kind);
        Assert.Equal(task, message.Message);
        Assert.Null(message.AnsweredTask);
        Assert.Equal(expectedSignalCount, _sandbox.Messenger.Sent.Count);
    }

    private async ValueTask<GroupMessage> PublishTaskAsync(long authorId, MessageAddressee addressee, long? replyToId)
    {
        GroupMessage draft = _sandbox.Group.AddReply(authorId, TaskText, replyToId);
        GroupMessage task = draft with { Addressee = addressee };
        _sandbox.Group.ReplaceMessage(task);
        return await _sandbox.PublishAsync(task);
    }
}
