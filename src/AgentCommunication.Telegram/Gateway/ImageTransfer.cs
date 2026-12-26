using TL;
using WTelegram;

namespace AgentCommunication.Telegram.Gateway;

/// <summary>Байти зображень в обидва боки в межах одного з'єднання.</summary>
internal sealed class ImageTransfer
{
    private readonly Client _client;
    private readonly LibraryCallRunner _calls;

    public ImageTransfer(Client client, LibraryCallRunner calls)
    {
        _client = client;
        _calls = calls;
    }

    public async ValueTask<byte[]> DownloadAsync(Channel group, ImageQuery query, CancellationToken cancellationToken)
    {
        // Посилання на файл старіють, тож повідомлення щоразу перечитується.
        InputMessageID messageId = new() { id = (int)query.MessageId };
        Messages_MessagesBase answer = await _calls.RunAsync(
            () => _client.Channels_GetMessages(group, messageId), cancellationToken);
        ImageSource source = ImageSourceBuilder.BuildSource(answer, query);

        using ImageBuffer content = new();
        await _calls.RunTransferAsync(
            progress => _client.DownloadFileAsync(
                source.Location, content, source.DataCenterId, source.SizeBytes, progress),
            cancellationToken);
        return content.ToArray();
    }

    public async ValueTask<UploadedImage> UploadAsync(OutgoingImage image, CancellationToken cancellationToken)
    {
        // Потік закриває сама бібліотека.
        MemoryStream content = new(image.Content.ToArray());
        InputFileBase file = await _calls.RunTransferAsync(
            progress => _client.UploadFileAsync(content, image.FileName, progress), cancellationToken);
        return UploadedImageBuilder.BuildImage(image, file);
    }
}
