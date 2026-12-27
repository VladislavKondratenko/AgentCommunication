using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AgentCommunication.Host.Features.Delivery.Unanswered;

/// <summary>Стежить, щоб задача з телефона не лишилася без жодного слова у відповідь (X64).</summary>
internal sealed class UnansweredTaskWorker : BackgroundService
{
    private static readonly TimeSpan CheckPeriod = TimeSpan.FromSeconds(30);

    private readonly IUnansweredTaskWatcher _watcher;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<UnansweredTaskWorker> _logger;

    public UnansweredTaskWorker(
        IUnansweredTaskWatcher watcher, TimeProvider timeProvider, ILogger<UnansweredTaskWorker> logger)
    {
        _watcher = watcher;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        bool wasFailing = false;
        while (stoppingToken.IsCancellationRequested is false)
        {
            Exception? failure = await FindFailureAsync(stoppingToken);
            WriteChange(failure, wasFailing);
            wasFailing = failure is not null;
            await Task.Delay(CheckPeriod, _timeProvider, stoppingToken);
        }
    }

    // Виняток із BackgroundService зупинив би весь процес, а з ним і доставку.
    private async ValueTask<Exception?> FindFailureAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _watcher.CheckTasksAsync(cancellationToken);
            return null;
        }
        catch (Exception exception) when (cancellationToken.IsCancellationRequested is false)
        {
            return exception;
        }
    }

    // Збій, що повторюється, потрапляє в журнал один раз.
    private void WriteChange(Exception? failure, bool wasFailing)
    {
        if (failure is not null && wasFailing is false)
        {
            _logger.LogError(failure, "Збій перевірки задач без відповіді, повторюємо");
        }
        else if (failure is null && wasFailing)
        {
            _logger.LogInformation("Перевірка задач без відповіді відновилася");
        }
    }
}
