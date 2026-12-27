using AgentCommunication.Domain.Messages;
using TL;

namespace AgentCommunication.Telegram.Gateway;

/// <summary>
/// Перевіряє щойно перечитане повідомлення: та сама група, те саме id, вкладення саме того виду й дозволеного розміру.
/// </summary>
internal static class AttachmentSourceBuilder
{
    public static AttachmentSource BuildSource(Messages_MessagesBase answer, AttachmentQuery query)
    {
        Message message = answer.Messages.OfType<Message>().FirstOrDefault(x => IsRequested(x, query))
            ?? throw AttachmentErrors.BuildMissing(query.Kind);

        MessageAttachment? attachment = AttachmentBuilder.BuildAttachment(message);
        if (attachment is null || attachment.Kind != query.Kind)
        {
            throw AttachmentErrors.BuildMissing(query.Kind);
        }

        if (attachment.SizeBytes > AttachmentLimits.MaximumBytes)
        {
            throw AttachmentErrors.BuildTooLarge(query.Kind);
        }

        (InputFileLocationBase location, int dataCenterId) = FindLocation(message.media)
            ?? throw AttachmentErrors.BuildMissing(query.Kind);
        return new()
        {
            Location = location,
            DataCenterId = dataCenterId,
            SizeBytes = attachment.SizeBytes,
            EditedAt = GroupMessageBuilder.FindEditTime(message),
        };
    }

    private static bool IsRequested(Message message, AttachmentQuery query) =>
        message.id == query.MessageId && GroupMessageBuilder.ComputePeerId(message.peer_id) == query.GroupId;

    private static (InputFileLocationBase Location, int DataCenterId)? FindLocation(MessageMedia media)
    {
        PhotoSizeBase? wholeDocument = null;
        return media switch
        {
            MessageMediaPhoto { photo: Photo photo } when AttachmentBuilder.FindLargestSize(photo) is PhotoSizeBase largest =>
                (photo.ToFileLocation(largest), photo.dc_id),
            MessageMediaDocument { document: Document document } =>
                (document.ToFileLocation(wholeDocument), document.dc_id),
            _ => null,
        };
    }
}
