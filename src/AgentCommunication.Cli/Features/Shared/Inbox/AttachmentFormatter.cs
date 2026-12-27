using AgentCommunication.Cli.Features.Shared.ForeignText;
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
    private readonly IForeignTextFormatter _foreignText;

    public AttachmentFormatter(ICommandGuide guide, IForeignTextFormatter foreignText)
    {
        _guide = guide;
        _foreignText = foreignText;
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
            AttachmentKind.Image => [FormatImage(message.Id, attachment, sessionId), .. BuildAlbumNote(message, shown)],
            AttachmentKind.File =>
            [
                .. BuildNameBlock(attachment),
                FormatFile(message.Id, attachment, sessionId),
                .. BuildAlbumNote(message, shown),
            ],
            AttachmentKind.Voice => [FormatVoice(attachment)],
            AttachmentKind.Other => [Texts.AttachmentOther, .. BuildAlbumNote(message, shown)],
            _ => [],
        };
    }

    private string FormatImage(long messageId, MessageAttachment attachment, string sessionId)
    {
        string size = FormatSize(attachment.SizeBytes);
        string command = _guide.BuildImageLine(sessionId, messageId);

        return Texts.Format(Texts.AttachmentImage, size, command);
    }

    private string FormatFile(long messageId, MessageAttachment attachment, string sessionId)
    {
        string size = FormatSize(attachment.SizeBytes);
        string command = _guide.BuildFileLine(sessionId, messageId);

        return Texts.Format(Texts.AttachmentFile, size, command);
    }

    // Назву дав відправник: у рядку утиліти вона могла б видати себе за її слова (A5).
    private IReadOnlyList<string> BuildNameBlock(MessageAttachment attachment)
    {
        if (string.IsNullOrWhiteSpace(attachment.FileName))
        {
            return [];
        }

        ForeignField name = new() { Label = Texts.FieldFileName, Text = attachment.FileName };
        return [_foreignText.FormatBlock([name])];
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

    // Підпис може мати лише одне повідомлення альбому, а решта — не дійти окремо. Перелік пишеться раз на альбом, хоч би
    // скільки його повідомлень було у виводі: повтор лише витрачав би токени.
    private static IReadOnlyList<string> BuildAlbumNote(GroupMessage message, IReadOnlyList<InboxMessage> shown)
    {
        if (message.Attachment?.AlbumId is not long albumId)
        {
            return [];
        }

        IReadOnlyList<InboxMessage> album =
        [
            .. shown.Where(x => IsInAlbum(x.GetAlbumMessage(), message.AuthorId, albumId)),
        ];
        bool isFirstShown = album.All(x => x.GetAlbumMessage().Id >= message.Id);
        if (isFirstShown is false)
        {
            return [];
        }

        IEnumerable<long> knownImageIds = album.SelectMany(x => x.AlbumImageIds ?? []);
        IEnumerable<long> knownFileIds = album.SelectMany(x => x.AlbumFileIds ?? []);
        long[] imageIds = [.. knownImageIds.Union(FindShownIds(album, AttachmentKind.Image)).Order()];
        long[] fileIds = [.. knownFileIds.Union(FindShownIds(album, AttachmentKind.File)).Order()];

        return
        [
            .. FormatAlbum(Texts.AttachmentAlbum, imageIds, message.Id),
            .. FormatAlbum(Texts.AttachmentFileAlbum, fileIds, message.Id),
        ];
    }

    private static bool IsInAlbum(GroupMessage message, long authorId, long albumId) =>
        message.AuthorId == authorId && message.Attachment?.AlbumId == albumId;

    private static IEnumerable<long> FindShownIds(IReadOnlyList<InboxMessage> album, AttachmentKind kind)
    {
        return album.Select(x => x.GetAlbumMessage()).Where(x => x.Attachment?.Kind == kind).Select(x => x.Id);
    }

    private static IReadOnlyList<string> FormatAlbum(string template, long[] ids, long messageId)
    {
        bool hasOthers = ids.Any(x => x != messageId);
        if (hasOthers is false)
        {
            return [];
        }

        string idList = string.Join(IdSeparator, ids);
        return [Texts.Format(template, ids.Length, idList)];
    }

    private static string FormatVoice(MessageAttachment attachment)
    {
        return string.IsNullOrWhiteSpace(attachment.Transcript) ? Texts.VoiceUnreadable : Texts.VoiceTranscribed;
    }
}
