using AgentCommunication.Host.Features.Claims;
using AgentCommunication.Telegram;

namespace AgentCommunication.Host.Features.Images.Download;

internal sealed class AttachmentDownloader : IAttachmentDownloader
{
    private readonly IGroupMessenger _messenger;
    private readonly IAttachmentFolder _folder;
    // Другий запит того самого вкладення дочекається першого й візьме готовий файл.
    private readonly GroupQueue _queue = new();

    public AttachmentDownloader(IGroupMessenger messenger, IAttachmentFolder folder)
    {
        _messenger = messenger;
        _folder = folder;
    }

    public ValueTask<string> FetchAsync(AttachmentQuery attachment, CancellationToken cancellationToken)
    {
        return _queue.RunAsync(
            attachment.GroupId, () => FetchCoreAsync(attachment, cancellationToken), cancellationToken);
    }

    private async ValueTask<string> FetchCoreAsync(AttachmentQuery attachment, CancellationToken cancellationToken)
    {
        string? path = null;
        while (path is null)
        {
            path = await _folder.AcquireFileAsync(attachment, cancellationToken)
                ?? await DownloadAsync(attachment, cancellationToken);
        }

        return path;
    }

    // Null — повідомлення змінили під час завантаження.
    private async ValueTask<string?> DownloadAsync(AttachmentQuery attachment, CancellationToken cancellationToken)
    {
        byte[] content = await _messenger.DownloadAttachmentAsync(attachment, cancellationToken);
        DownloadedAttachment downloaded = new()
        {
            Source = attachment,
            Extension = AttachmentExtensions.GetExtension(attachment.Kind, content),
            Content = content,
        };
        return await _folder.SaveFileAsync(downloaded, cancellationToken);
    }
}
