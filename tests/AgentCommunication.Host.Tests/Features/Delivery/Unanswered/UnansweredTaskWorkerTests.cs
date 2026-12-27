using AgentCommunication.Host.Features.Delivery.Unanswered;
using AgentCommunication.Host.Tests.Features.Claims.Mocks;
using Microsoft.Extensions.Logging;
using NSubstitute;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Delivery.Unanswered;

public sealed class UnansweredTaskWorkerTests
{
    private readonly IUnansweredTaskWatcher _watcher = Substitute.For<IUnansweredTaskWatcher>();
    private readonly TaskCompletionSource _recovered = new();

    private int _checkCount;

    [Fact(DisplayName = "Збій проходу не зупиняє працівника, а в журналі — один запис про збій і один про відновлення")]
    public async Task Execute_WhenPassKeepsFailing()
    {
        TimeSpan timeout = TimeSpan.FromSeconds(10);
        LogRecorder log = new();
        using ILoggerFactory loggerFactory = LoggerFactory.Create(builder => builder.AddProvider(log));
        ILogger<UnansweredTaskWorker> logger = loggerFactory.CreateLogger<UnansweredTaskWorker>();
        _watcher.When(x => x.CheckTasksAsync(Arg.Any<CancellationToken>())).Do(_ => FailSeveralTimes());
        using UnansweredTaskWorker worker = new(_watcher, new HastyTimeProvider(), logger);

        await worker.StartAsync(CancellationToken.None);
        await _recovered.Task.WaitAsync(timeout);
        await worker.StopAsync(CancellationToken.None);

        Assert.Equal([LogLevel.Error, LogLevel.Information], log.Levels);
    }

    private void FailSeveralTimes()
    {
        const int failureCount = 3;
        _checkCount++;
        if (_checkCount <= failureCount)
        {
            throw new IOException();
        }

        // Другий успіх означає, що перший уже записано в журнал.
        if (_checkCount > failureCount + 1)
        {
            _recovered.TrySetResult();
        }
    }
}
