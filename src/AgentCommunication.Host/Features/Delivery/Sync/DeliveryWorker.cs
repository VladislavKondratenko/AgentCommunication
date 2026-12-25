using AgentCommunication.Telegram;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AgentCommunication.Host.Features.Delivery.Sync;

/// <summary>Читає події груп і стежить за з'єднанням, доки процес живий.</summary>
internal sealed class DeliveryWorker : BackgroundService
{
    // Межа про відновлення зв'язку не сповіщає, тож стан перевіряємо самі: це читання властивості, без мережі.
    private static readonly TimeSpan CheckPeriod = TimeSpan.FromSeconds(5);
    // Стрічка ніколи не завершується успішно, тож відновленням вважаємо таку тривалість без збоїв.
    private static readonly TimeSpan StableAfter = TimeSpan.FromMinutes(1);

    private readonly IGroupFeed _feed;
    private readonly IGroupRoster _roster;
    private readonly IGroupSynchronizer _synchronizer;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<DeliveryWorker> _logger;

    public DeliveryWorker(
        IGroupFeed feed,
        IGroupRoster roster,
        IGroupSynchronizer synchronizer,
        TimeProvider timeProvider,
        ILogger<DeliveryWorker> logger)
    {
        _feed = feed;
        _roster = roster;
        _synchronizer = synchronizer;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        Task reading = RunRepeatedlyAsync(ReadFeedAsync, stoppingToken);
        Task watching = RunRepeatedlyAsync(WatchGroupsAsync, stoppingToken);
        return Task.WhenAll(reading, watching);
    }

    private async Task RunRepeatedlyAsync(Func<CancellationToken, ValueTask> action, CancellationToken cancellationToken)
    {
        TimeSpan? failurePause = null;
        while (cancellationToken.IsCancellationRequested is false)
        {
            long startedAt = _timeProvider.GetTimestamp();
            Exception? failure = await FindFailureAsync(action, cancellationToken);

            bool wasStable = _timeProvider.GetElapsedTime(startedAt) >= StableAfter;
            TimeSpan? previousPause = wasStable ? null : failurePause;
            failurePause = failure is null ? null : RetryPause.ComputeNext(previousPause);
            WriteChange(failure, previousPause);

            TimeSpan pause = failurePause ?? CheckPeriod;
            await Task.Delay(pause, _timeProvider, cancellationToken);
        }
    }

    // Виняток із BackgroundService зупинив би весь процес, а з ним і відповіді вікну.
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

    private void WriteChange(Exception? failure, TimeSpan? previousPause)
    {
        if (failure is not null && previousPause is null)
        {
            _logger.LogError(failure, "Збій доставки повідомлень, повторюємо з паузами");
        }
        else if (failure is null && previousPause is not null)
        {
            _logger.LogInformation("Доставка повідомлень відновилася");
        }
    }

    private async ValueTask WatchGroupsAsync(CancellationToken cancellationToken)
    {
        await _roster.UpdateAsync(cancellationToken);
        IReadOnlyList<long> groupIds = await _roster.FindBehindGroupsAsync(cancellationToken);
        foreach (long groupId in groupIds)
        {
            // Кінця не чекаємо: повільна група затримала б інших. Збої обробляє сам синхронізатор.
            _ = _synchronizer.ReadMissedAsync(groupId, cancellationToken).AsTask();
        }
    }

    private async ValueTask ReadFeedAsync(CancellationToken cancellationToken)
    {
        await using IAsyncEnumerator<GroupEvent> events =
            _feed.ReadAllAsync(cancellationToken).GetAsyncEnumerator(cancellationToken);
        ValueTask<bool> next = events.MoveNextAsync();
        // Стрічка збирає події лише від початку читання, тож історію перечитуємо після нього: між ними нічого не зникне.
        _synchronizer.Reset();
        while (await next)
        {
            // Кінця не чекаємо з тієї самої причини; порядок подій групи береже синхронізатор.
            _ = _synchronizer.AcceptAsync(events.Current, cancellationToken).AsTask();
            next = events.MoveNextAsync();
        }
    }
}
