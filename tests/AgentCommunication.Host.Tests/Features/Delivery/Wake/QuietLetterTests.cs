using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Tests.Features.Claims.Mocks;
using AgentCommunication.Host.Tests.Features.Delivery.Mocks;
using AgentCommunication.Protocol.Agents;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Delivery.Wake;

public sealed class QuietLetterTests : IAsyncLifetime
{
    private const string Chat = "chat";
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

    [Fact(DisplayName = "Чужа задача нікого не будить, але дістається першому, хто звернеться")]
    public async Task ForeignTask_WhenNoOrchestrator()
    {
        await _sandbox.OpenChannelAsync(Chat, _token);
        await PublishAsync(FakeGroup.ColleagueId, TaskText);

        await _sandbox.SendSignalsAsync(_token);
        IReadOnlyList<InboxMessage> received = await _sandbox.OpenChatAsync(Chat, _token);

        Assert.Empty(_sandbox.Messenger.Sent);
        Assert.Single(received);
    }

    [Theory(DisplayName = "Оркестратора чужа задача й чужа розмова не будять, а чекають на його наступний хід")]
    [InlineData(TaskText)]
    [InlineData("Усім привіт")]
    public async Task ForeignMessage_WhenOrchestratorIsIdle(string text)
    {
        await _sandbox.SetOrchestratorAsync(Chat, _token);
        await PublishAsync(FakeGroup.ColleagueId, text);

        await _sandbox.SendSignalsAsync(_token);
        IReadOnlyList<InboxMessage> received = await _sandbox.OpenChatAsync(Chat, _token);

        Assert.Empty(_sandbox.Messenger.Sent);
        Assert.Single(received);
    }

    [Fact(DisplayName = "Чужа задача у відповідь на заявку чату його будить")]
    public async Task ForeignTask_WhenItIsReply()
    {
        SubmitClaimResult claim = await _sandbox.SubmitAsync(Chat, "src", _token);
        await _sandbox.OpenChannelAsync(Chat, _token);
        GroupMessage task = _sandbox.Group.AddReply(FakeGroup.ColleagueId, TaskText, claim.ClaimId);
        await _sandbox.PublishAsync(task);

        await _sandbox.SendSignalsAsync(_token);

        Assert.Single(_sandbox.Messenger.Sent);
    }

    [Fact(DisplayName = "Тиха задача не заважає: про задачу власника чат отримує сигнал одразу")]
    public async Task OwnerTask_WhenForeignTaskIsUnread()
    {
        await _sandbox.OpenChannelAsync(Chat, _token);
        await PublishAsync(FakeGroup.ColleagueId, TaskText);
        await _sandbox.SendSignalsAsync(_token);
        GroupMessage task = await PublishAsync(FakeGroup.OwnerId, TaskText);

        await _sandbox.SendSignalsAsync(_token);

        SentSignal signal = Assert.Single(_sandbox.Messenger.Sent);
        Assert.Contains($"(повідомлення {task.Id})", signal.Text, StringComparison.Ordinal);
    }

    [Fact(DisplayName = "Після порції лишилися тільки тихі листи: нового сигналу немає")]
    public async Task Portion_WhenRestIsQuiet()
    {
        const int messageLength = 4000;
        string longText = new('а', messageLength);
        TimeSpan pause = TimeSpan.FromHours(1);
        await _sandbox.SetOrchestratorAsync(Chat, _token);
        await PublishAsync(FakeGroup.OwnerId, longText);
        await PublishAsync(FakeGroup.ColleagueId, longText);
        await _sandbox.SendSignalsAsync(_token);

        IReadOnlyList<InboxMessage> portion = await _sandbox.OpenChatAsync(Chat, _token);
        IReadOnlyList<InboxMessage> next = await ReadAfterSignalsAsync(pause);

        Assert.Single(portion);
        Assert.Single(_sandbox.Messenger.Sent);
        Assert.Single(next);
    }

    private async ValueTask<IReadOnlyList<InboxMessage>> ReadAfterSignalsAsync(TimeSpan pause)
    {
        _sandbox.AdvanceTime(pause);
        await _sandbox.SendSignalsAsync(_token);
        return await _sandbox.OpenChatAsync(Chat, _token);
    }

    private ValueTask<GroupMessage> PublishAsync(long authorId, string text)
    {
        GroupMessage message = _sandbox.Group.AddMessage(authorId, text);
        return _sandbox.PublishAsync(message);
    }
}
