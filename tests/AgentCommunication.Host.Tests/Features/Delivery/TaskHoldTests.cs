using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Tests.Features.Claims.Mocks;
using AgentCommunication.Host.Tests.Features.Delivery.Mocks;
using AgentCommunication.Protocol.Agents;
using AgentCommunication.Telegram;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Delivery;

public sealed class TaskHoldTests : IAsyncLifetime
{
    private const string Holder = "holder";
    private const string Other = "other";

    private static readonly TimeSpan Night = TimeSpan.FromHours(9);
    private static readonly TimeSpan Moment = TimeSpan.FromSeconds(1);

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

    [Theory(DisplayName = "Нічну задачу чат тримає 10 хвилин від призначення, навіть якщо її відредагували")]
    [InlineData(600, false)]
    [InlineData(601, true)]
    public async Task Hold_WhenTaskIsOld(int holdingSeconds, bool isAvailable)
    {
        TimeSpan holding = TimeSpan.FromSeconds(holdingSeconds);
        GroupMessage task = _sandbox.Group.AddMessage(FakeGroup.OwnerId, "#задача Полагодити вхід");
        await _sandbox.PublishAsync(task);
        _sandbox.AdvanceTime(Night);
        await OpenChannelsAsync();
        await _sandbox.SendSignalsAsync(_token);
        GroupMessage edited = task with { Text = "#задача Інша", EditedAt = _sandbox.Clock.GetUtcNow() };
        await _sandbox.PublishAsync(GroupEventKind.Edited, edited, _token);
        _sandbox.AdvanceTime(holding);

        IReadOnlyList<InboxMessage> received = await _sandbox.OpenChatAsync(Other, _token);

        bool hasTask = received.Count > 0;
        Assert.Equal(isAvailable, hasTask);
    }

    [Fact(DisplayName = "Задача у відповідь чатові: 10 хвилин — від отримання, а не від часу повідомлення")]
    public async Task Hold_WhenAddressedTaskArrivesLate()
    {
        SubmitClaimResult claim = await _sandbox.SubmitAsync(Holder, "src", _token);
        GroupMessage task = _sandbox.Group.AddReply(FakeGroup.OwnerId, "#задача Полагодити вхід", claim.ClaimId);
        _sandbox.AdvanceTime(Night);
        await OpenChannelsAsync();
        await _sandbox.PublishAsync(task);

        IReadOnlyList<InboxMessage> other = await _sandbox.OpenChatAsync(Other, _token);
        IReadOnlyList<InboxMessage> holder = await _sandbox.OpenChatAsync(Holder, _token);

        Assert.Empty(other);
        Assert.Single(holder);
    }

    // Задача дістається тому, хто звертався останнім.
    private async ValueTask OpenChannelsAsync()
    {
        await _sandbox.OpenChannelAsync(Other, _token);
        _sandbox.AdvanceTime(Moment);
        await _sandbox.OpenChannelAsync(Holder, _token);
    }
}
