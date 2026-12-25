using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Delivery.Sync;
using AgentCommunication.Host.Tests.Features.Claims.Mocks;
using AgentCommunication.Protocol.Agents;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Delivery;

public sealed class MissedMessagesTests : IDisposable
{
    private const string Chat = "chat";
    private const string TaskText = "#задача Полагодити вхід";

    private readonly HostSandbox _sandbox = new();
    private readonly CancellationToken _token = CancellationToken.None;

    [Fact(DisplayName = "Задачі, написані до підключення групи, не доставляються, а нові — так")]
    public async Task ReadMissed_WhenGroupIsNew()
    {
        _sandbox.Group.AddMessage(FakeGroup.OwnerId, TaskText);
        await _sandbox.ReadMissedAsync(_token);
        GroupMessage fresh = _sandbox.Group.AddMessage(FakeGroup.OwnerId, TaskText);
        await _sandbox.PublishAsync(fresh, _token);

        IReadOnlyList<InboxMessage> received = await _sandbox.ReadAsync(Chat, _token);

        InboxMessage message = Assert.Single(received);
        Assert.Equal(fresh, message.Message);
    }

    [Fact(DisplayName = "Після розриву пропущене дочитується з історії, а вже доставлене не повторюється")]
    public async Task ReadMissed_WhenReconnected()
    {
        await _sandbox.ReadMissedAsync(_token);
        GroupMessage delivered = _sandbox.Group.AddMessage(FakeGroup.OwnerId, TaskText);
        await _sandbox.PublishAsync(delivered, _token);
        await _sandbox.ReadAsync(Chat, _token);

        _sandbox.SetConnected(false);
        await _sandbox.ReadMissedAsync(_token);
        GroupMessage missed = _sandbox.Group.AddMessage(FakeGroup.OwnerId, TaskText);
        GroupMessage live = _sandbox.Group.AddMessage(FakeGroup.OwnerId, TaskText);
        _sandbox.SetConnected(true);
        // Нова подія до синхронізації не має перескочити через пропущене.
        await _sandbox.PublishAsync(live, _token);
        await _sandbox.ReadMissedAsync(_token);
        await _sandbox.PublishAsync(live, _token);
        IReadOnlyList<InboxMessage> received = await _sandbox.ReadAsync(Chat, _token);

        IEnumerable<GroupMessage> messages = received.Select(x => x.Message);
        Assert.Equal([missed, live], messages);
    }

    [Fact(DisplayName = "Збій під час дочитування повторюється наступною синхронізацією без утрат")]
    public async Task ReadMissed_WhenReadFails()
    {
        await _sandbox.ReadMissedAsync(_token);
        _sandbox.ReopenServices();
        _sandbox.Group.AddMessage(FakeGroup.OwnerId, TaskText);
        _sandbox.Group.IsReadFailing = true;
        await _sandbox.ReadMissedAsync(_token);
        _sandbox.Group.IsReadFailing = false;
        _sandbox.AdvanceTime(RetryPause.First);

        await _sandbox.ReadMissedAsync(_token);
        IReadOnlyList<InboxMessage> received = await _sandbox.ReadAsync(Chat, _token);

        Assert.Single(received);
    }

    public void Dispose()
    {
        _sandbox.Dispose();
    }
}
