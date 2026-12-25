using System.Threading.Channels;
using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Claims;
using AgentCommunication.Host.Features.Delivery.Inbox;
using AgentCommunication.Host.Features.Delivery.Sync;
using AgentCommunication.Host.Tests.Features.Claims.Mocks;
using AgentCommunication.Protocol.Agents;
using AgentCommunication.Telegram;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Delivery.Sync;

public sealed class GroupFailureTests : IDisposable
{
    private const string TaskText = "#задача Полагодити вхід";

    private readonly HostSandbox _sandbox = new();
    private readonly CancellationToken _token = CancellationToken.None;

    [Fact(DisplayName = "Пауза групи зростає від 5 секунд до 5 хвилин, у журналі лише збій і відновлення")]
    public async Task ReadMissed_WhenGroupKeepsFailing()
    {
        int[] expectedPauses = [5, 10, 20, 40, 80, 160, 300, 300];
        _sandbox.Group.FailingGroupId = FakeGroup.GroupId;
        List<int> pauses = [];
        await _sandbox.ReadMissedAsync(_token);

        foreach (int _ in expectedPauses)
        {
            int pause = await MeasurePauseAsync();
            pauses.Add(pause);
        }

        _sandbox.Group.FailingGroupId = null;
        await MeasurePauseAsync();

        Assert.Equal(expectedPauses, pauses);
        Assert.Equal([LogLevel.Error, LogLevel.Information], _sandbox.Log.Levels);
    }

    [Fact(DisplayName = "Пошкоджений стан доставки виявляється до звернення в мережу")]
    public async Task ReadMissed_WhenStateIsBroken()
    {
        string path = Path.Combine(_sandbox.DataFolder, DeliveryState.FileName);
        await File.WriteAllTextAsync(path, "{ broken");

        await Assert.ThrowsAnyAsync<Exception>(() => _sandbox.ReadMissedAsync(_token).AsTask());

        Assert.Equal(0, _sandbox.Group.ReadCount);
    }

    [Fact(DisplayName = "Перша група зависла під час читання: другу все одно дочитано, і її події доходять")]
    public async Task Execute_WhenOtherGroupHangs()
    {
        TimeSpan timeout = TimeSpan.FromSeconds(10);
        AgentChat chat = new() { SessionId = "chat", GroupId = FakeGroup.OtherGroupId };
        IChatInbox inbox = _sandbox.GetService<IChatInbox>();
        _sandbox.SetProjects(FakeGroup.GroupId, FakeGroup.OtherGroupId);
        _sandbox.Group.HangingGroupId = FakeGroup.GroupId;
        Channel<GroupEvent> events = Channel.CreateUnbounded<GroupEvent>();
        using DeliveryWorker worker = BuildWorker(events);
        GroupMessage hanging = _sandbox.Group.AddMessage(FakeGroup.OwnerId, TaskText);

        await worker.StartAsync(_token);
        await WaitSyncedAsync(timeout);
        GroupMessage task = _sandbox.Group.AddToOtherGroup(FakeGroup.OwnerId, TaskText);
        PublishToFeed(events, hanging);
        PublishToFeed(events, task);
        IReadOnlyList<InboxMessage> received = await inbox.WaitAsync(chat, _token).AsTask().WaitAsync(timeout);
        await worker.StopAsync(_token);

        InboxMessage message = Assert.Single(received);
        Assert.Equal(task, message.Message);
    }

    public void Dispose()
    {
        _sandbox.Dispose();
    }

    private static void PublishToFeed(Channel<GroupEvent> events, GroupMessage message)
    {
        GroupEvent groupEvent = new()
        {
            Kind = GroupEventKind.Added,
            GroupId = message.GroupId,
            MessageId = message.Id,
            Message = message,
        };
        events.Writer.TryWrite(groupEvent);
    }

    private DeliveryWorker BuildWorker(Channel<GroupEvent> events)
    {
        IGroupFeed feed = Substitute.For<IGroupFeed>();
        feed.ReadAllAsync(Arg.Any<CancellationToken>())
            .Returns(call => events.Reader.ReadAllAsync(call.Arg<CancellationToken>()));
        IGroupRoster roster = _sandbox.GetService<IGroupRoster>();
        IGroupSynchronizer synchronizer = _sandbox.GetService<IGroupSynchronizer>();
        return new(feed, roster, synchronizer, new HastyTimeProvider(), NullLogger<DeliveryWorker>.Instance);
    }

    private async ValueTask WaitSyncedAsync(TimeSpan timeout)
    {
        ISyncSchedule schedule = _sandbox.GetService<ISyncSchedule>();
        using CancellationTokenSource cancellation = new(timeout);
        while (schedule.IsSynced(FakeGroup.OtherGroupId) is false)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(10), cancellation.Token);
        }
    }

    // Скільки секунд минає до наступного звернення до групи.
    private async ValueTask<int> MeasurePauseAsync()
    {
        int initialReadCount = _sandbox.Group.ReadCount;
        int seconds = 0;
        while (_sandbox.Group.ReadCount == initialReadCount)
        {
            seconds++;
            _sandbox.AdvanceTime(TimeSpan.FromSeconds(1));
            await _sandbox.ReadMissedAsync(_token);
        }

        return seconds;
    }
}
