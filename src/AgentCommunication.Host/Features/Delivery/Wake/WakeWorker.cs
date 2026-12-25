using AgentCommunication.Host.Features.Delivery.Inbox;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AgentCommunication.Host.Features.Delivery.Wake;

/// <summary>Будить чати, щойно для них щось з'явилося, і стежить, чи вони ще відкриті (X43).</summary>
internal sealed class WakeWorker : BackgroundService
{
    private static readonly TimeSpan CheckPeriod = TimeSpan.FromSeconds(10);

    // Чат, що саме звернувся, встигає сам забрати лист, а кілька листів поспіль стають одним сигналом.
    private static readonly TimeSpan SettlePause = TimeSpan.FromMilliseconds(500);

    private readonly IChatWaker _waker;
    private readonly IReachableChats _reachableChats;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<WakeWorker> _logger;

    public WakeWorker(
        IChatWaker waker, IReachableChats reachableChats, TimeProvider timeProvider, ILogger<WakeWorker> logger)
    {
        _waker = waker;
        _reachableChats = reachableChats;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        Task waking = RunSignalsAsync(stoppingToken);
        Task checking = RunChecksAsync(stoppingToken);
        return Task.WhenAll(waking, checking);
    }

    private async Task RunSignalsAsync(CancellationToken cancellationToken)
    {
        Exception? failure = null;
        while (cancellationToken.IsCancellationRequested is false)
        {
            Task change = _reachableChats.GetNextChange();
            failure = await RunAsync(_waker.SendSignalsAsync, failure, cancellationToken);
            await WaitChangeAsync(change, cancellationToken);
            await Task.Delay(SettlePause, _timeProvider, cancellationToken);
        }
    }

    private async Task RunChecksAsync(CancellationToken cancellationToken)
    {
        Exception? failure = null;
        while (cancellationToken.IsCancellationRequested is false)
        {
            await Task.Delay(CheckPeriod, _timeProvider, cancellationToken);
            failure = await RunAsync(_waker.RemoveClosedChatsAsync, failure, cancellationToken);
        }
    }

    private async ValueTask WaitChangeAsync(Task change, CancellationToken cancellationToken)
    {
        using CancellationTokenSource waiting = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        Task pause = Task.Delay(CheckPeriod, _timeProvider, waiting.Token);
        await Task.WhenAny(change, pause);

        await waiting.CancelAsync();
        cancellationToken.ThrowIfCancellationRequested();
    }

    // Збій, що повторюється, потрапляє в журнал один раз.
    private async ValueTask<Exception?> RunAsync(
        Func<CancellationToken, ValueTask> action, Exception? previous, CancellationToken cancellationToken)
    {
        Exception? failure = await FindFailureAsync(action, cancellationToken);
        if (failure is not null && previous is null)
        {
            _logger.LogError(failure, "Збій сигналів чатам, повторюємо");
        }
        else if (failure is null && previous is not null)
        {
            _logger.LogInformation("Сигнали чатам відновилися");
        }

        return failure;
    }

    // Виняток із BackgroundService зупинив би весь процес, а з ним і доставку.
    private static async ValueTask<Exception?> FindFailureAsync(
        Func<CancellationToken, ValueTask> action, CancellationToken cancellationToken)
    {
        try
        {
            await action(cancellationToken);
            return null;
        }
        catch (Exception exception) when (cancellationToken.IsCancellationRequested is false)
        {
            return exception;
        }
    }
}
