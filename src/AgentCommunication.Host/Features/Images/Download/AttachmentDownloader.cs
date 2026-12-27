using System.Collections.Concurrent;
using AgentCommunication.Host.Features.Claims;
using AgentCommunication.Protocol.Agents;
using AgentCommunication.Telegram;

namespace AgentCommunication.Host.Features.Images.Download;

internal sealed class AttachmentDownloader : IAttachmentDownloader
{
    private readonly IGroupMessenger _messenger;
    private readonly IAttachmentFolder _folder;
    // Другий запит того самого вкладення дочекається першого й візьме готовий файл.
    private readonly GroupQueue _queue = new();
    // Редакція, з якої взято готовий файл. Лише в пам'яті: файлів попереднього запуску тека не віддає.
    private readonly ConcurrentDictionary<AttachmentQuery, DateTimeOffset> _editTimes = new();

    public AttachmentDownloader(IGroupMessenger messenger, IAttachmentFolder folder)
    {
        _messenger = messenger;
        _folder = folder;
    }

    public ValueTask<DownloadedFile> FetchAsync(AttachmentQuery attachment, CancellationToken cancellationToken)
    {
        return _queue.RunAsync(
            attachment.GroupId, () => FetchCoreAsync(attachment, cancellationToken), cancellationToken);
    }

    private async ValueTask<DownloadedFile> FetchCoreAsync(
        AttachmentQuery attachment, CancellationToken cancellationToken)
    {
        string? path = null;
        while (path is null)
        {
            path = await _folder.AcquireFileAsync(attachment, cancellationToken)
                ?? await DownloadAsync(attachment, cancellationToken);
        }

        bool isEdited = _editTimes.TryGetValue(attachment, out DateTimeOffset editedAt);
        return new() { Path = path, EditedAt = isEdited ? editedAt : null };
    }

    // Null — повідомлення змінили під час завантаження.
    private async ValueTask<string?> DownloadAsync(AttachmentQuery attachment, CancellationToken cancellationToken)
    {
        AttachmentContent source = await _messenger.DownloadAttachmentAsync(attachment, cancellationToken);
        DownloadedAttachment downloaded = new()
        {
            Source = attachment,
            Extension = AttachmentExtensions.GetExtension(attachment.Kind, source.Content),
            Content = source.Content,
        };
        // До запису: готовий файл без часу зміни видавався б незміненим.
        SetEditTime(attachment, source.EditedAt);
        return await _folder.SaveFileAsync(downloaded, cancellationToken);
    }

    private void SetEditTime(AttachmentQuery attachment, DateTimeOffset? editedAt)
    {
        if (editedAt is DateTimeOffset time)
        {
            _editTimes[attachment] = time;
        }
        else
        {
            _editTimes.TryRemove(attachment, out _);
        }
    }
}
