using AgentCommunication.Host.Features.Delivery.Questions;
using AgentCommunication.Host.Tests.Features.Claims.Mocks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Delivery.Questions;

public sealed class QuestionWorkerTests : IAsyncLifetime
{
    private static readonly TimeSpan CheckPeriod = TimeSpan.FromSeconds(15);

    private readonly FakeTimeProvider _time = new();
    private readonly IQuestionPoller _poller = Substitute.For<IQuestionPoller>();
    private readonly LogRecorder _log = new();
    private readonly CancellationToken _token = CancellationToken.None;
    private readonly ILoggerFactory _loggerFactory;
    private readonly QuestionWorker _worker;

    private int _checkCount;
    private int _failureCount;

    public QuestionWorkerTests()
    {
        _loggerFactory = LoggerFactory.Create(builder => builder.AddProvider(_log));
        _worker = new(_poller, _time, _loggerFactory.CreateLogger<QuestionWorker>());
        _poller.When(x => x.CheckQuestionsAsync(Arg.Any<CancellationToken>())).Do(_ => CountCheck());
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

    [Fact(DisplayName = "Запитання перевіряються не частіше ніж раз на 15 секунд")]
    public async Task Execute_WhenTimePasses()
    {
        const int expectedCount = 2;
        TimeSpan expectedElapsed = CheckPeriod * expectedCount;
        DateTimeOffset start = _time.GetUtcNow();
        await _worker.StartAsync(_token);

        await AdvanceUntilAsync(expectedCount);

        TimeSpan elapsed = _time.GetUtcNow() - start;
        Assert.True(elapsed >= expectedElapsed);
    }

    [Fact(DisplayName = "Збій проходу не зупиняє працівника, а в журналі — один запис про збій і один про відновлення")]
    public async Task Execute_WhenPassFails()
    {
        const int failureCount = 3;
        // Другий успіх означає, що перший уже записано в журнал.
        const int expectedCount = failureCount + 2;
        _failureCount = failureCount;
        await _worker.StartAsync(_token);

        await AdvanceUntilAsync(expectedCount);

        Assert.Equal([LogLevel.Error, LogLevel.Information], _log.Levels);
    }

    private void CountCheck()
    {
        int number = Interlocked.Increment(ref _checkCount);
        if (number <= _failureCount)
        {
            throw new IOException();
        }
    }

    // Час іде малими кроками, бо паузу працівник створює у власному потоці.
    private async ValueTask AdvanceUntilAsync(int expectedCount)
    {
        TimeSpan timeout = TimeSpan.FromSeconds(30);
        TimeSpan step = TimeSpan.FromSeconds(1);
        TimeSpan pause = TimeSpan.FromMilliseconds(1);
        using CancellationTokenSource cancellation = new(timeout);
        while (Volatile.Read(ref _checkCount) < expectedCount)
        {
            await Task.Delay(pause, cancellation.Token);
            _time.Advance(step);
        }
    }
}
