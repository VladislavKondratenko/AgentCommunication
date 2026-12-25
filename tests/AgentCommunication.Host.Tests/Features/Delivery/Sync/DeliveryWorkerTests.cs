using System.Runtime.CompilerServices;
using AgentCommunication.Host.Features.Delivery.Sync;
using AgentCommunication.Host.Tests.Features.Claims.Mocks;
using AgentCommunication.Telegram;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Delivery.Sync;

public sealed class DeliveryWorkerTests
{
    private readonly IGroupFeed _feed = Substitute.For<IGroupFeed>();
    private readonly IGroupRoster _roster = Substitute.For<IGroupRoster>();
    private readonly IGroupSynchronizer _synchronizer = Substitute.For<IGroupSynchronizer>();
    private readonly List<string> _steps = [];

    private int _updateCount;

    [Fact(DisplayName = "Стрічку починають читати до скидання груп, а збій дочитування не зупиняє подій")]
    public async Task Execute_WhenStarted()
    {
        TimeSpan timeout = TimeSpan.FromSeconds(10);
        TaskCompletionSource accepted = new();
        _feed.ReadAllAsync(Arg.Any<CancellationToken>()).Returns(call => ReadEventsAsync(call.Arg<CancellationToken>()));
        _roster.UpdateAsync(Arg.Any<CancellationToken>()).Throws(new IOException());
        _synchronizer.When(x => x.Reset()).Do(_ => _steps.Add("reset"));
        _synchronizer.When(x => x.AcceptAsync(Arg.Any<GroupEvent>(), Arg.Any<CancellationToken>())).Do(_ =>
        {
            _steps.Add("accept");
            accepted.SetResult();
        });
        DeliveryWorker worker = new(_feed, _roster, _synchronizer, TimeProvider.System, NullLogger<DeliveryWorker>.Instance);

        await worker.StartAsync(CancellationToken.None);
        await accepted.Task.WaitAsync(timeout);
        await worker.StopAsync(CancellationToken.None);

        Assert.Equal(["read", "reset", "accept"], _steps);
    }

    [Fact(DisplayName = "Збій, що повторюється, потрапляє в журнал один раз, як і відновлення після нього")]
    public async Task Execute_WhenRefreshKeepsFailing()
    {
        TimeSpan timeout = TimeSpan.FromSeconds(10);
        TaskCompletionSource recovered = new();
        LogRecorder log = new();
        using ILoggerFactory loggerFactory = LoggerFactory.Create(builder => builder.AddProvider(log));
        ILogger<DeliveryWorker> logger = loggerFactory.CreateLogger<DeliveryWorker>();
        _feed.ReadAllAsync(Arg.Any<CancellationToken>()).Returns(call => WaitForeverAsync(call.Arg<CancellationToken>()));
        _roster.FindBehindGroupsAsync(Arg.Any<CancellationToken>()).Returns([]);
        _roster.When(x => x.UpdateAsync(Arg.Any<CancellationToken>())).Do(_ => FailSeveralTimes(recovered));
        DeliveryWorker worker = new(_feed, _roster, _synchronizer, new HastyTimeProvider(), logger);

        await worker.StartAsync(CancellationToken.None);
        await recovered.Task.WaitAsync(timeout);
        await worker.StopAsync(CancellationToken.None);

        Assert.Equal([LogLevel.Error, LogLevel.Information], log.Levels);
    }

    private void FailSeveralTimes(TaskCompletionSource recovered)
    {
        const int failureCount = 4;
        _updateCount++;
        if (_updateCount <= failureCount)
        {
            throw new IOException();
        }

        // Другий успіх означає, що перший уже записано в журнал.
        if (_updateCount > failureCount + 1)
        {
            recovered.TrySetResult();
        }
    }

    private static async IAsyncEnumerable<GroupEvent> WaitForeverAsync(
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await Task.Delay(Timeout.Infinite, cancellationToken);
        yield break;
    }

    private async IAsyncEnumerable<GroupEvent> ReadEventsAsync([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        _steps.Add("read");
        await Task.Yield();
        yield return new() { Kind = GroupEventKind.Deleted, GroupId = -100, MessageId = 1 };
        await Task.Delay(Timeout.Infinite, cancellationToken);
    }
}
