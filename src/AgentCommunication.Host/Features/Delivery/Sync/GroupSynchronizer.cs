using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Claims;
using AgentCommunication.Host.Features.Claims.History;
using AgentCommunication.Host.Features.Delivery.Inbox;
using AgentCommunication.Host.Features.Delivery.Routing;
using AgentCommunication.Telegram;
using Microsoft.Extensions.Logging;

namespace AgentCommunication.Host.Features.Delivery.Sync;

internal sealed class GroupSynchronizer : IGroupSynchronizer
{
    private readonly ISyncSchedule _schedule;
    private readonly IGroupHistory _history;
    private readonly IMessageDispatcher _dispatcher;
    private readonly IChatInbox _inbox;
    private readonly IChangedAttachmentCleaner _attachmentCleaner;
    private readonly ILogger<GroupSynchronizer> _logger;
    private readonly GroupQueue _queue = new();

    public GroupSynchronizer(
        ISyncSchedule schedule,
        IGroupHistory history,
        IMessageDispatcher dispatcher,
        IChatInbox inbox,
        IChangedAttachmentCleaner attachmentCleaner,
        ILogger<GroupSynchronizer> logger)
    {
        _schedule = schedule;
        _history = history;
        _dispatcher = dispatcher;
        _inbox = inbox;
        _attachmentCleaner = attachmentCleaner;
        _logger = logger;
    }

    public ValueTask ReadMissedAsync(long groupId, CancellationToken cancellationToken)
    {
        return _queue.RunAsync(groupId, () => TryReadMissedAsync(groupId, cancellationToken), cancellationToken);
    }

    public ValueTask AcceptAsync(GroupEvent groupEvent, CancellationToken cancellationToken)
    {
        return _queue.RunAsync(
            groupEvent.GroupId, () => TryAcceptAsync(groupEvent, cancellationToken), cancellationToken);
    }

    public void Reset()
    {
        _schedule.Reset();
    }

    private async ValueTask TryReadMissedAsync(long groupId, CancellationToken cancellationToken)
    {
        // Поки черга доходила, групу могло дочитати попереднє звернення.
        if (_schedule.IsDue(groupId) is false)
        {
            return;
        }

        try
        {
            await ReadMissedCoreAsync(groupId, cancellationToken);
        }
        catch (Exception exception) when (cancellationToken.IsCancellationRequested is false)
        {
            SetFailed(groupId, exception);
        }
    }

    private async ValueTask TryAcceptAsync(GroupEvent groupEvent, CancellationToken cancellationToken)
    {
        try
        {
            await AcceptCoreAsync(groupEvent, cancellationToken);
        }
        catch (Exception exception) when (cancellationToken.IsCancellationRequested is false)
        {
            // Група знову «не наздогнала», тож пропущене дочитає наступна синхронізація.
            SetFailed(groupEvent.GroupId, exception);
        }
    }

    private async ValueTask ReadMissedCoreAsync(long groupId, CancellationToken cancellationToken)
    {
        long version = _schedule.Version;
        bool wasFailing = _schedule.IsFailing(groupId);
        MessageBatch batch = new()
        {
            GroupId = groupId,
            Kind = MessageBatchKind.History,
            Messages = await _history.FetchMessagesAsync(groupId, cancellationToken),
        };
        await _attachmentCleaner.AcceptHistoryAsync(batch, cancellationToken);
        await _dispatcher.DispatchAsync(batch, cancellationToken);

        _schedule.SetSynced(groupId, version);
        if (wasFailing)
        {
            _logger.LogInformation("Групу {GroupId} знову прочитано", groupId);
        }
    }

    private async ValueTask AcceptCoreAsync(GroupEvent groupEvent, CancellationToken cancellationToken)
    {
        _schedule.CheckConnection();
        await _attachmentCleaner.AcceptEventAsync(groupEvent, cancellationToken);
        // Історія приймає події й тоді, коли скриньки чекають синхронізації: за нею агент бачить чинні заявки.
        await _history.ApplyAsync(groupEvent, cancellationToken);
        if (groupEvent.Message is not GroupMessage message)
        {
            await _inbox.RemoveMessageAsync(groupEvent, cancellationToken);
            return;
        }

        // Подія групи, що не наздогнала, зсунула б позицію повз пропущене. Її дочитає синхронізація.
        if (_schedule.IsSynced(groupEvent.GroupId) is false)
        {
            return;
        }

        MessageBatch batch = new()
        {
            GroupId = groupEvent.GroupId,
            Kind = groupEvent.Kind is GroupEventKind.Added ? MessageBatchKind.Added : MessageBatchKind.Edited,
            Messages = [message],
        };
        await _dispatcher.DispatchAsync(batch, cancellationToken);
    }

    // Журнал отримує лише перехід до збою: повтори кожні кілька секунд сховали б у ньому решту.
    private void SetFailed(long groupId, Exception exception)
    {
        if (_schedule.IsFailing(groupId) is false)
        {
            _logger.LogError(exception, "Не вдалося опрацювати групу {GroupId}, повторюємо з паузами", groupId);
        }

        _schedule.SetFailed(groupId);
    }
}
