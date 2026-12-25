using AgentCommunication.Host.Features.Delivery.Inbox;
using AgentCommunication.Host.Features.Delivery.Wake;
using AgentCommunication.Host.Tests.Features.Claims.Mocks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Delivery.Wake;

public sealed class WakeWorkerTests : IAsyncLifetime
{
    private static readonly TimeSpan CheckPeriod = TimeSpan.FromSeconds(10);

    private readonly FakeTimeProvider _time = new();
    private readonly IChatWaker _waker = Substitute.For<IChatWaker>();
    private readonly LogRecorder _log = new();
    private readonly CancellationToken _token = CancellationToken.None;
    private readonly ILoggerFactory _loggerFactory;
    private readonly ReachableChats _reachableChats;
    private readonly WakeWorker _worker;

    private int _wakeCount;
    private int _checkCount;
    private int _failureCount;

    public WakeWorkerTests()
    {
        _loggerFactory = LoggerFactory.Create(builder => builder.AddProvider(_log));
        _reachableChats = new(_time);
        _worker = new(_waker, _reachableChats, _time, _loggerFactory.CreateLogger<WakeWorker>());
        _waker.When(x => x.SendSignalsAsync(Arg.Any<CancellationToken>())).Do(_ => CountWake());
        _waker.When(x => x.RemoveClosedChatsAsync(Arg.Any<CancellationToken>()))
            .Do(_ => Interlocked.Increment(ref _checkCount));
    }

    public Task InitializeAsync()
    {
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        await _worker.StopAsync(_token);
        _worker.Dispose();
        _loggerFactory.Dispose();
    }

    [Fact(DisplayName = "Зміна будить працівника одразу, не чекаючи планової перевірки")]
    public async Task Execute_WhenChangeIsPublished()
    {
        const int expectedCount = 2;
        await _worker.StartAsync(_token);
        await AdvanceUntilAsync(() => Volatile.Read(ref _wakeCount) > 0);
        DateTimeOffset start = _time.GetUtcNow();

        _reachableChats.PublishChange();
        await AdvanceUntilAsync(() => Volatile.Read(ref _wakeCount) == expectedCount);

        TimeSpan elapsed = _time.GetUtcNow() - start;
        Assert.True(elapsed < CheckPeriod);
    }

    [Fact(DisplayName = "Без змін працівник усе одно перевіряє листи й канали, але не частіше ніж раз на 10 секунд")]
    public async Task Execute_WhenNothingChanges()
    {
        const int expectedCount = 2;
        await _worker.StartAsync(_token);
        DateTimeOffset start = _time.GetUtcNow();

        await AdvanceUntilAsync(() => Volatile.Read(ref _wakeCount) == expectedCount);
        await AdvanceUntilAsync(() => Volatile.Read(ref _checkCount) > 0);

        TimeSpan elapsed = _time.GetUtcNow() - start;
        Assert.True(elapsed >= CheckPeriod);
    }

    [Fact(DisplayName = "Збій проходу не зупиняє працівника, а в журналі — один запис про збій і один про відновлення")]
    public async Task Execute_WhenPassFails()
    {
        const int failureCount = 3;
        // Другий успіх означає, що перший уже записано в журнал.
        const int expectedCount = failureCount + 2;
        _failureCount = failureCount;
        await _worker.StartAsync(_token);

        await AdvanceUntilAsync(() => Volatile.Read(ref _wakeCount) == expectedCount);

        Assert.Equal([LogLevel.Error, LogLevel.Information], _log.Levels);
    }

    private void CountWake()
    {
        int number = Interlocked.Increment(ref _wakeCount);
        if (_failureCount > 0)
        {
            // Наступний прохід одразу: інакше тест чекав би планових перевірок.
            _reachableChats.PublishChange();
        }

        if (number <= _failureCount)
        {
            throw new IOException();
        }
    }

    // Час іде малими кроками, бо паузи працівник створює у власному потоці вже після сигналу.
    private async ValueTask AdvanceUntilAsync(Func<bool> isReached)
    {
        TimeSpan timeout = TimeSpan.FromSeconds(30);
        TimeSpan step = TimeSpan.FromMilliseconds(100);
        TimeSpan pause = TimeSpan.FromMilliseconds(1);
        using CancellationTokenSource cancellation = new(timeout);
        while (isReached() is false)
        {
            await Task.Delay(pause, cancellation.Token);
            _time.Advance(step);
        }
    }
}
