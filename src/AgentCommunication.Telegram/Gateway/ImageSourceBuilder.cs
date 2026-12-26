using AgentCommunication.Domain.Messages;
using TL;

namespace AgentCommunication.Telegram.Gateway;

/// <summary>Перевіряє щойно перечитане повідомлення: та сама група, те саме id, зображення дозволеного розміру.</summary>
internal static class ImageSourceBuilder
{
    public static ImageSource BuildSource(Messages_MessagesBase answer, ImageQuery query)
    {
        Message message = answer.Messages.OfType<Message>().FirstOrDefault(x => IsRequested(x, query))
            ?? throw ImageErrors.BuildMissing();

        MessageAttachment? attachment = AttachmentBuilder.BuildAttachment(message);
        if (attachment is not { Kind: AttachmentKind.Image })
        {
            throw ImageErrors.BuildMissing();
        }

        if (attachment.SizeBytes > ImageLimits.MaximumBytes)
        {
            throw ImageErrors.BuildTooLarge();
        }

        (InputFileLocationBase location, int dataCenterId) = FindLocation(message.media);
        return new() { Location = location, DataCenterId = dataCenterId, SizeBytes = attachment.SizeBytes };
    }

    private static bool IsRequested(Message message, ImageQuery query) =>
        message.id == query.MessageId && GroupMessageBuilder.ComputePeerId(message.peer_id) == query.GroupId;

    private static (InputFileLocationBase Location, int DataCenterId) FindLocation(MessageMedia media)
    {
        PhotoSizeBase? wholeDocument = null;
        return media switch
        {
            MessageMediaPhoto { photo: Photo photo } when AttachmentBuilder.FindLargestSize(photo) is PhotoSizeBase largest =>
                (photo.ToFileLocation(largest), photo.dc_id),
            MessageMediaDocument { document: Document document } =>
                (document.ToFileLocation(wholeDocument), document.dc_id),
            _ => throw ImageErrors.BuildMissing(),
        };
    }
}
