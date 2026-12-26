using AgentCommunication.Cli.Features.Shared.Guidance;
using AgentCommunication.Cli.Resources;
using AgentCommunication.Domain.Messages;
using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Cli.Features.Shared.Inbox;

internal sealed class AttachmentFormatter : IAttachmentFormatter
{
    private const double BytesInKilobyte = 1024;
    private const double BytesInMegabyte = 1024 * 1024;
    private const string IdSeparator = ", ";

    private readonly ICommandGuide _guide;

    public AttachmentFormatter(ICommandGuide guide)
    {
        _guide = guide;
    }

    public IReadOnlyList<string> BuildLines(GroupMessage message, IReadOnlyList<InboxMessage> shown, string sessionId)
    {
        MessageAttachment? attachment = message.Attachment;
        if (attachment is null)
        {
            return [];
        }

        return attachment.Kind switch
        {
            AttachmentKind.Image => [FormatImage(message, sessionId), .. BuildAlbumNote(message, shown)],
            AttachmentKind.Voice => [FormatVoice(attachment)],
            AttachmentKind.Other => [Texts.AttachmentOther, .. BuildAlbumNote(message, shown)],
            _ => [],
        };
    }

    private string FormatImage(GroupMessage message, string sessionId)
    {
        long sizeBytes = message.Attachment?.SizeBytes ?? 0;
        string size = FormatSize(sizeBytes);
        string command = _guide.BuildImageLine(sessionId, message.Id);

        return Texts.Format(Texts.AttachmentImage, size, command);
    }

    private static string FormatSize(long sizeBytes)
    {
        if (sizeBytes < BytesInMegabyte)
        {
            double kilobytes = Math.Ceiling(sizeBytes / BytesInKilobyte);
            return Texts.Format(Texts.SizeKilobytes, kilobytes);
        }

        double megabytes = sizeBytes / BytesInMegabyte;
        return Texts.Format(Texts.SizeMegabytes, megabytes);
    }

    // Підпис має лише одне зображення альбому, а решта може не дійти окремо. Один рядок на альбом, хоч би скільки його
    // повідомлень було у виводі: повтор лише витрачав би токени.
    private static IReadOnlyList<string> BuildAlbumNote(GroupMessage message, IReadOnlyList<InboxMessage> shown)
    {
        if (message.Attachment?.AlbumId is not long albumId)
        {
            return [];
        }

        IReadOnlyList<InboxMessage> album =
        [
            .. shown.Where(x => x.Message.AuthorId == message.AuthorId && x.Message.Attachment?.AlbumId == albumId),
        ];
        IEnumerable<long> shownIds = album
            .Where(x => x.Message.Attachment is { Kind: AttachmentKind.Image })
            .Select(x => x.Message.Id);
        long[] imageIds = [.. album.SelectMany(x => x.AlbumImageIds ?? []).Union(shownIds).Order()];
        bool isFirstShown = album.All(x => x.Message.Id >= message.Id);
        bool hasOthers = imageIds.Any(x => x != message.Id);
        if (isFirstShown is false || hasOthers is false)
        {
            return [];
        }

        string idList = string.Join(IdSeparator, imageIds);
        return [Texts.Format(Texts.AttachmentAlbum, imageIds.Length, idList)];
    }

    private static string FormatVoice(MessageAttachment attachment)
    {
        return string.IsNullOrWhiteSpace(attachment.Transcript) ? Texts.VoiceUnreadable : Texts.VoiceTranscribed;
    }
}
