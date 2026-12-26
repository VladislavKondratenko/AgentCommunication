using System.Collections.Concurrent;
using System.Collections.Immutable;
using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Delivery.Inbox;
using AgentCommunication.Host.Features.Images.Download;
using AgentCommunication.Telegram;
using Microsoft.Extensions.Logging;

namespace AgentCommunication.Host.Features.Delivery.Sync;

internal sealed class ChangedImageCleaner : IChangedImageCleaner
{
    // Коли востаннє редаговано кожне повідомлення із зображенням. Лише в пам'яті: новий процес починає з порожньої теки.
    private readonly ConcurrentDictionary<long, ImmutableDictionary<long, DateTimeOffset?>> _editTimes = new();
    private readonly IImageFolder _folder;
    private readonly ILogger<ChangedImageCleaner> _logger;

    public ChangedImageCleaner(IImageFolder folder, ILogger<ChangedImageCleaner> logger)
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
        _editTimes[groupEvent.GroupId] = groupEvent.Message is GroupMessage message && IsImage(message)
            ? known.SetItem(messageId, message.EditedAt)
            : known.Remove(messageId);
    }

    public async ValueTask AcceptHistoryAsync(MessageBatch history, CancellationToken cancellationToken)
    {
        ImmutableDictionary<long, DateTimeOffset?> known = GetEditTimes(history.GroupId);
        ImmutableDictionary<long, DateTimeOffset?> current =
            history.Messages.Where(IsImage).ToImmutableDictionary(x => x.Id, x => x.EditedAt);
        // Невідоме, але вже редаговане теж сюди потрапляє: його могли завантажити ще до першого читання історії.
        IEnumerable<long> editedIds = current.Where(x => known.GetValueOrDefault(x.Key) != x.Value).Select(x => x.Key);
        IEnumerable<long> missingIds = known.Keys.Except(current.Keys);

        if (await TryRemoveAsync(history.GroupId, [.. editedIds, .. missingIds], cancellationToken))
        {
            _editTimes[history.GroupId] = current;
        }
    }

    private static bool IsImage(GroupMessage message)
    {
        return message.Attachment is { Kind: AttachmentKind.Image };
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
                ImageQuery image = new() { GroupId = groupId, MessageId = messageId };
                await _folder.RemoveFileAsync(image, cancellationToken);
            }

            return true;
        }
        catch (Exception exception) when (cancellationToken.IsCancellationRequested is false)
        {
            _logger.LogWarning(exception, "Не вдалося стерти змінені зображення групи {GroupId}", groupId);
            return false;
        }
    }
}
