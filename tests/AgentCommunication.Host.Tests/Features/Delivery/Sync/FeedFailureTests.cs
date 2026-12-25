using System.Runtime.CompilerServices;
using System.Threading.Channels;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Claims;
using AgentCommunication.Host.Features.Delivery.Sync;
using AgentCommunication.Host.Tests.Features.Claims.Mocks;
using AgentCommunication.Host.Tests.Features.Delivery.Mocks;
using AgentCommunication.Protocol.Agents;
using AgentCommunication.Telegram;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Delivery.Sync;

public sealed class FeedFailureTests : IDisposable
{
    private const string TaskText = "#задача Полагодити вхід";

    private readonly HostSandbox _sandbox = new();
    private readonly CancellationToken _token = CancellationToken.None;
    private readonly Channel<GroupEvent> _events = Channel.CreateUnbounded<GroupEvent>();

    private bool _hasFailed;

    [Fact(DisplayName = "Стрічка обірвалася через завеликий розрив: пропущене дочитано з історії, далі події йдуть як завжди")]
    public async Task Execute_WhenFeedFails()
    {
        await _sandbox.ReadMissedAsync(_token);
        GroupMessage missed = _sandbox.Group.AddMessage(FakeGroup.OwnerId, TaskText);
        using DeliveryWorker worker = BuildWorker();

        await worker.StartAsync(_token);
        GroupMessage firstTask = await WaitTaskAsync();
        GroupMessage live = _sandbox.Group.AddMessage(FakeGroup.OwnerId, TaskText);
        PublishToFeed(live);
        GroupMessage secondTask = await WaitTaskAsync();
        await worker.StopAsync(_token);

        Assert.True(_hasFailed);
        Assert.Equal(missed, firstTask);
        Assert.Equal(live, secondTask);
    }

    public void Dispose()
    {
        _sandbox.Dispose();
    }

    private DeliveryWorker BuildWorker()
    {
        IGroupFeed feed = Substitute.For<IGroupFeed>();
        feed.ReadAllAsync(Arg.Any<CancellationToken>()).Returns(call => ReadEventsAsync(call.Arg<CancellationToken>()));
        IGroupSynchronizer synchronizer = _sandbox.GetService<IGroupSynchronizer>();
        IGroupRoster roster = _sandbox.GetService<IGroupRoster>();
        return new(feed, roster, synchronizer, new HastyTimeProvider(), NullLogger<DeliveryWorker>.Instance);
    }

    private async IAsyncEnumerable<GroupEvent> ReadEventsAsync([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        if (_hasFailed is false)
        {
            _hasFailed = true;
            throw new DomainException(ErrorCode.TelegramFailed, "gap is too long");
        }

        await foreach (GroupEvent groupEvent in _events.Reader.ReadAllAsync(cancellationToken))
        {
            yield return groupEvent;
        }
    }

    private void PublishToFeed(GroupMessage message)
    {
        GroupEvent groupEvent = new()
        {
            Kind = GroupEventKind.Added,
            GroupId = message.GroupId,
            MessageId = message.Id,
            Message = message,
        };
        _events.Writer.TryWrite(groupEvent);
    }

    private async ValueTask<GroupMessage> WaitTaskAsync()
    {
        AgentChat chat = new() { SessionId = "chat", GroupId = FakeGroup.GroupId };
        IReadOnlyList<InboxMessage> received = await _sandbox.WaitMessagesAsync(chat);
        return Assert.Single(received).Message;
    }
}
