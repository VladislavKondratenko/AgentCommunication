using TL;
using WTelegram;

namespace AgentCommunication.Telegram.Gateway;

/// <summary>Байти вкладень із групи й зображень у групу в межах одного з'єднання.</summary>
internal sealed class AttachmentTransfer
{
    private readonly Client _client;
    private readonly LibraryCallRunner _calls;
    private readonly SupergroupFinder _groups;

    public AttachmentTransfer(Client client, LibraryCallRunner calls, SupergroupFinder groups)
    {
        _client = client;
        _calls = calls;
        _groups = groups;
    }

    public async ValueTask<AttachmentContent> DownloadAsync(
        AttachmentQuery query, CancellationToken cancellationToken)
    {
        Channel group = await _groups.FindAsync(query.GroupId, cancellationToken);
        // Посилання на файл старіють, тож повідомлення щоразу перечитується.
        InputMessageID messageId = new() { id = (int)query.MessageId };
        Messages_MessagesBase answer = await _calls.RunAsync(
            () => _client.Channels_GetMessages(group, messageId), cancellationToken);
        AttachmentSource source = AttachmentSourceBuilder.BuildSource(answer, query);

        using AttachmentBuffer content = new(query.Kind);
        await _calls.RunTransferAsync(
            progress => _client.DownloadFileAsync(
                source.Location, content, source.DataCenterId, source.SizeBytes, progress),
            cancellationToken);
        return new() { Content = content.ToArray(), EditedAt = source.EditedAt };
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
