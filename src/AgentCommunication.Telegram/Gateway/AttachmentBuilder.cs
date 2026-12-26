using AgentCommunication.Domain.Messages;
using TL;

namespace AgentCommunication.Telegram.Gateway;

/// <summary>Вкладення повідомлення бібліотеки → доменне. Назву файла не читає навмисно: це чужий текст (A5).</summary>
internal static class AttachmentBuilder
{
    /// <summary>Null — самий текст; попередній перегляд посилання вкладенням не є.</summary>
    public static MessageAttachment? BuildAttachment(Message message)
    {
        if (message.media is null or MessageMediaWebPage)
        {
            return null;
        }

        bool isInAlbum = message.flags.HasFlag(Message.Flags.has_grouped_id);
        return new()
        {
            Kind = FindKind(message.media),
            SizeBytes = FindSize(message.media),
            AlbumId = isInAlbum ? message.grouped_id : null,
        };
    }

    public static PhotoSizeBase? FindLargestSize(Photo photo) => photo.sizes is { Length: > 0 } ? photo.LargestPhotoSize : null;

    private static AttachmentKind FindKind(MessageMedia media)
    {
        return media switch
        {
            MessageMediaPhoto { photo: Photo } => AttachmentKind.Image,
            MessageMediaDocument { document: Document document } => FindDocumentKind(document),
            _ => AttachmentKind.Other,
        };
    }

    private static AttachmentKind FindDocumentKind(Document document)
    {
        DocumentAttribute[] attributes = document.attributes ?? [];
        if (attributes.Any(IsVoiceMark))
        {
            return AttachmentKind.Voice;
        }

        bool isSticker = attributes.Any(x => x is DocumentAttributeSticker or DocumentAttributeCustomEmoji);
        bool isImage = document.mime_type is "image/png" or "image/jpeg" or "image/webp";
        return isImage && isSticker is false ? AttachmentKind.Image : AttachmentKind.Other;
    }

    // Музика має той самий атрибут, але без цієї ознаки.
    private static bool IsVoiceMark(DocumentAttribute attribute) =>
        attribute is DocumentAttributeAudio audio && audio.flags.HasFlag(DocumentAttributeAudio.Flags.voice);

    private static long FindSize(MessageMedia media)
    {
        return media switch
        {
            MessageMediaPhoto { photo: Photo photo } => FindLargestSize(photo)?.FileSize ?? 0,
            MessageMediaDocument { document: Document document } => document.size,
            _ => 0,
        };
    }
}
