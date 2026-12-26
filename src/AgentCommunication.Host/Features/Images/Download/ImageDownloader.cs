using AgentCommunication.Host.Features.Claims;
using AgentCommunication.Host.Features.Images.Formats;
using AgentCommunication.Telegram;

namespace AgentCommunication.Host.Features.Images.Download;

internal sealed class ImageDownloader : IImageDownloader
{
    private readonly IGroupMessenger _messenger;
    private readonly IImageFolder _folder;
    // Другий запит того самого зображення дочекається першого й візьме готовий файл.
    private readonly GroupQueue _queue = new();

    public ImageDownloader(IGroupMessenger messenger, IImageFolder folder)
    {
        _messenger = messenger;
        _folder = folder;
    }

    public ValueTask<string> FetchAsync(AgentChat chat, long messageId, CancellationToken cancellationToken)
    {
        ImageQuery image = new() { GroupId = chat.GroupId, MessageId = messageId };
        return _queue.RunAsync(chat.GroupId, () => FetchCoreAsync(image, cancellationToken), cancellationToken);
    }

    private async ValueTask<string> FetchCoreAsync(ImageQuery image, CancellationToken cancellationToken)
    {
        string? path = null;
        while (path is null)
        {
            path = await _folder.AcquireFileAsync(image, cancellationToken)
                ?? await DownloadAsync(image, cancellationToken);
        }

        return path;
    }

    // Null — повідомлення змінили під час завантаження.
    private async ValueTask<string?> DownloadAsync(ImageQuery image, CancellationToken cancellationToken)
    {
        byte[] content = await _messenger.DownloadImageAsync(image, cancellationToken);
        DownloadedImage downloaded = new()
        {
            Source = image,
            Format = ImageFormats.GetFormat(content),
            Content = content,
        };
        return await _folder.SaveFileAsync(downloaded, cancellationToken);
    }
}
