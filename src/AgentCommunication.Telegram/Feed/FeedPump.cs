using AgentCommunication.Telegram.Gateway;
using Microsoft.Extensions.Logging;

namespace AgentCommunication.Telegram.Feed;

/// <summary>
/// Telegram нумерує події групи. Пропуск у нумерації або нове з'єднання — привід дочитати те, чого не доставлено.
/// </summary>
internal sealed class FeedPump : IFeedPump
{
    private readonly IGroupWhitelist _whitelist;
    private readonly IGroupEventPublisher _publisher;
    private readonly ILogger<FeedPump> _logger;
    private readonly Dictionary<long, int> _positions = [];

    public FeedPump(IGroupWhitelist whitelist, IGroupEventPublisher publisher, ILogger<FeedPump> logger)
    {
        _whitelist = whitelist;
        _publisher = publisher;
        _logger = logger;
    }

    public async ValueTask RunAsync(ITelegramGateway gateway, CancellationToken cancellationToken)
    {
        await CheckAllAsync(gateway, cancellationToken);
        await foreach (GatewaySignal signal in gateway.ReadSignalsAsync(cancellationToken))
        {
            if (signal.Kind == GatewaySignalKind.AllOutdated)
            {
                await CheckAllAsync(gateway, cancellationToken);
            }
            else if (_whitelist.IsAllowed(signal.GroupId))
            {
                await ApplySignalAsync(gateway, signal, cancellationToken);
            }
        }
    }

    private async ValueTask ApplySignalAsync(
        ITelegramGateway gateway, GatewaySignal signal, CancellationToken cancellationToken)
    {
        bool isKnown = _positions.TryGetValue(signal.GroupId, out int position);
        int expected = position + signal.PositionStep;
        if (signal.Kind == GatewaySignalKind.GroupOutdated || (isKnown && expected < signal.Position))
        {
            await CheckGroupAsync(gateway, signal.GroupId, cancellationToken);
        }
        else if (isKnown is false || expected == signal.Position)
        {
            _positions[signal.GroupId] = signal.Position;
            PublishAll(signal.Events);
        }
    }

    private async ValueTask CheckAllAsync(ITelegramGateway gateway, CancellationToken cancellationToken)
    {
        IReadOnlyList<long> groupIds = await FindGroupsAsync(gateway, cancellationToken);
        foreach (long groupId in groupIds.Where(_whitelist.IsAllowed))
        {
            await CheckGroupAsync(gateway, groupId, cancellationToken);
        }
    }

    private async ValueTask<IReadOnlyList<long>> FindGroupsAsync(
        ITelegramGateway gateway, CancellationToken cancellationToken)
    {
        try
        {
            return await gateway.GetSupergroupIdsAsync(cancellationToken);
        }
        catch (GatewayException exception) when (IsConnectionAlive(exception))
        {
            _logger.LogWarning("Не вдалося отримати список груп: {Failure}", exception.Failure);
            return [];
        }
    }

    private async ValueTask CheckGroupAsync(
        ITelegramGateway gateway, long groupId, CancellationToken cancellationToken)
    {
        try
        {
            if (_positions.TryGetValue(groupId, out int position))
            {
                GroupPosition known = new() { GroupId = groupId, Value = position };
                await ReadMissedAsync(gateway, known, cancellationToken);
            }
            else
            {
                GroupPosition current = await gateway.ReadPositionAsync(groupId, cancellationToken);
                _positions[groupId] = current.Value;
            }
        }
        catch (GatewayException exception) when (IsConnectionAlive(exception))
        {
            // Одна недоступна група не має зупиняти стрічку решти; наступна звірка спробує знову.
            _logger.LogWarning("Не вдалося звірити групу {GroupId}: {Failure}", groupId, exception.Failure);
            AcceptRefusal(groupId, exception);
        }
    }

    private async ValueTask ReadMissedAsync(
        ITelegramGateway gateway, GroupPosition position, CancellationToken cancellationToken)
    {
        GroupPosition current = position;
        bool hasMore = true;
        while (hasMore)
        {
            GroupChanges changes = await gateway.ReadChangesAsync(current, cancellationToken);
            _positions[current.GroupId] = changes.Position;
            // Позиція, що не зрушила, означала б нескінченний цикл: решти подій так само не отримати.
            bool isStuck = changes.IsFinal is false && changes.Position <= current.Value;
            if (changes.IsTruncated || isStuck)
            {
                _logger.LogWarning("Частину подій групи {GroupId} пропущено", current.GroupId);
                _publisher.CloseReaders();
                return;
            }

            PublishAll(changes.Events);
            hasMore = changes.IsFinal is false;
            current = current with { Value = changes.Position };
        }
    }

    // Остаточна відмова за відомою позицією: з неї вже не дочитати, тож починаємо з нової й кажемо про втрату.
    private void AcceptRefusal(long groupId, GatewayException refusal)
    {
        if (refusal.Failure == GatewayFailure.Rejected && _positions.Remove(groupId))
        {
            _publisher.CloseReaders();
        }
    }

    private void PublishAll(IReadOnlyList<GroupEvent> events)
    {
        foreach (GroupEvent groupEvent in events.Where(groupEvent => _whitelist.IsAllowed(groupEvent.GroupId)))
        {
            _publisher.Publish(groupEvent);
        }
    }

    private static bool IsConnectionAlive(GatewayException exception) =>
        exception.Failure is not GatewayFailure.Unavailable and not GatewayFailure.Revoked;
}
