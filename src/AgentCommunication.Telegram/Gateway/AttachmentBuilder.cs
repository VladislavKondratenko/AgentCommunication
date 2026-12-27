using AgentCommunication.Domain.Messages;
using TL;

namespace AgentCommunication.Telegram.Gateway;

/// <summary>Вкладення повідомлення бібліотеки → доменне. Назва файла — чужий текст: лише для показу (A5).</summary>
internal static class AttachmentBuilder
{
    /// <summary>Null — самий текст; попередній перегляд посилання вкладенням не є.</summary>
    public static MessageAttachment? BuildAttachment(Message message)
    {
        if (message.media is null or MessageMediaWebPage)
        {
            return null;
        }

        AttachmentKind kind = FindKind(message.media);
        bool isInAlbum = message.flags.HasFlag(Message.Flags.has_grouped_id);
        return new()
        {
            Kind = kind,
            SizeBytes = FindSize(message.media),
            FileName = kind == AttachmentKind.File ? FindFileName(message.media) : null,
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
        if (isImage && isSticker is false)
        {
            return AttachmentKind.Image;
        }

        bool isFile = attributes.Any(x => x is DocumentAttributeFilename) && attributes.Any(IsMediaMark) is false;
        return isFile ? AttachmentKind.File : AttachmentKind.Other;
    }

    // Стікери, відео й музика теж мають назву файла, але не передаються (X59).
    private static bool IsMediaMark(DocumentAttribute attribute)
    {
        return attribute is DocumentAttributeSticker
            or DocumentAttributeCustomEmoji
            or DocumentAttributeVideo
            or DocumentAttributeAnimated
            or DocumentAttributeAudio;
    }

    // Музика має той самий атрибут, але без цієї ознаки.
    private static bool IsVoiceMark(DocumentAttribute attribute) =>
        attribute is DocumentAttributeAudio audio && audio.flags.HasFlag(DocumentAttributeAudio.Flags.voice);

    private static string? FindFileName(MessageMedia media)
    {
        DocumentAttribute[] attributes = media is MessageMediaDocument { document: Document document }
            ? document.attributes ?? []
            : [];
        DocumentAttributeFilename? name = attributes.OfType<DocumentAttributeFilename>().FirstOrDefault();
        return FileNameBuilder.BuildName(name?.file_name);
    }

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
