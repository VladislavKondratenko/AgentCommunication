using TL;

namespace AgentCommunication.Telegram.Tests.Mocks;

/// <summary>Повідомлення бібліотеки з вкладеннями.</summary>
internal static class MediaSamples
{
    public const long GroupId = -1000000000042;
    public const long ChannelId = 42;
    public const int MessageId = 7;
    public const int DataCenterId = 4;

    public static Message BuildMessage(MessageMedia? media)
    {
        return new()
        {
            id = MessageId,
            peer_id = new PeerChannel { channel_id = ChannelId },
            message = "text",
            date = DateTime.UnixEpoch,
            media = media,
        };
    }

    public static Messages_ChannelMessages BuildAnswer(params MessageBase[] messages) =>
        new() { messages = messages, chats = [], users = [] };

    public static MessageMediaPhoto BuildPhoto(params PhotoSizeBase[] sizes)
    {
        Photo photo = new() { sizes = sizes, dc_id = DataCenterId, file_reference = [] };
        return new() { photo = photo };
    }

    public static MessageMediaDocument BuildDocument(string mimeType, params DocumentAttribute[] attributes)
    {
        Document document = new()
        {
            mime_type = mimeType,
            attributes = attributes,
            dc_id = DataCenterId,
            file_reference = [],
        };
        return new() { document = document };
    }

    public static MessageMediaDocument BuildSizedFile(long sizeBytes)
    {
        DocumentAttributeFilename name = new() { file_name = ".env" };
        Document document = new()
        {
            mime_type = "application/octet-stream",
            size = sizeBytes,
            attributes = [name],
            dc_id = DataCenterId,
            file_reference = [],
        };
        return new() { document = document };
    }

    public static MessageMediaDocument BuildSizedImage(long sizeBytes)
    {
        Document document = new()
        {
            mime_type = "image/png",
            size = sizeBytes,
            attributes = [],
            dc_id = DataCenterId,
            file_reference = [],
        };
        return new() { document = document };
    }
}
