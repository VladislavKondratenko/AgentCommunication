using System.Collections.Concurrent;
using System.Collections.Immutable;
using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Delivery.Inbox;
using AgentCommunication.Host.Features.Images.Download;
using AgentCommunication.Telegram;
using Microsoft.Extensions.Logging;

namespace AgentCommunication.Host.Features.Delivery.Sync;

internal sealed class ChangedAttachmentCleaner : IChangedAttachmentCleaner
{
    // Коли востаннє редаговано кожне повідомлення із зображенням чи файлом. Лише в пам'яті: новий процес починає з порожньої теки.
    private readonly ConcurrentDictionary<long, ImmutableDictionary<long, DateTimeOffset?>> _editTimes = new();
    private readonly IAttachmentFolder _folder;
    private readonly ILogger<ChangedAttachmentCleaner> _logger;

    public ChangedAttachmentCleaner(IAttachmentFolder folder, ILogger<ChangedAttachmentCleaner> logger)
    {
        _folder = folder;
        _logger = logger;
    }

    public async ValueTask AcceptEventAsync(GroupEvent groupEvent, CancellationToken cancellationToken)
    {
        long messageId = groupEvent.MessageId;
        bool isDone = groupEvent.Kind is GroupEventKind.Added
            || await TryRemoveAsync(groupEvent.GroupId, [messageId], cancellationToken);
        if (isDone is false)
        {
            // Відоме лишається старим, тож наступне порівняння з історією спробує ще раз.
            return;
        }

        ImmutableDictionary<long, DateTimeOffset?> known = GetEditTimes(groupEvent.GroupId);
        _editTimes[groupEvent.GroupId] = groupEvent.Message is GroupMessage message && IsDownloadable(message)
            ? known.SetItem(messageId, message.EditedAt)
            : known.Remove(messageId);
    }

    public async ValueTask AcceptHistoryAsync(MessageBatch history, CancellationToken cancellationToken)
    {
        ImmutableDictionary<long, DateTimeOffset?> known = GetEditTimes(history.GroupId);
        ImmutableDictionary<long, DateTimeOffset?> current =
            history.Messages.Where(IsDownloadable).ToImmutableDictionary(x => x.Id, x => x.EditedAt);
        // Невідоме, але вже редаговане теж сюди потрапляє: його могли завантажити ще до першого читання історії.
        IEnumerable<long> editedIds = current.Where(x => known.GetValueOrDefault(x.Key) != x.Value).Select(x => x.Key);
        IEnumerable<long> missingIds = known.Keys.Except(current.Keys);

        if (await TryRemoveAsync(history.GroupId, [.. editedIds, .. missingIds], cancellationToken))
        {
            _editTimes[history.GroupId] = current;
        }
    }

    private static bool IsDownloadable(GroupMessage message)
    {
        return message.Attachment is { Kind: AttachmentKind.Image or AttachmentKind.File };
    }

    private ImmutableDictionary<long, DateTimeOffset?> GetEditTimes(long groupId)
    {
        return _editTimes.GetValueOrDefault(groupId) ?? [];
    }

    private async ValueTask<bool> TryRemoveAsync(
        long groupId, IReadOnlyList<long> messageIds, CancellationToken cancellationToken)
    {
        try
        {
            foreach (long messageId in messageIds)
            {
                await _folder.RemoveFilesAsync(groupId, messageId, cancellationToken);
            }

            return true;
        }
        catch (Exception exception) when (cancellationToken.IsCancellationRequested is false)
        {
            _logger.LogWarning(exception, "Не вдалося стерти змінені вкладення групи {GroupId}", groupId);
            return false;
        }
    }
}
