using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Claims.History;
using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Host.Features.Delivery.Inbox;

internal sealed class AlbumFinder : IAlbumFinder
{
    private readonly IGroupHistory _history;

    public AlbumFinder(IGroupHistory history)
    {
        _history = history;
    }

    public InboxMessage FillAlbumIds(InboxMessage inbox)
    {
        GroupMessage message = inbox.GetAlbumMessage();
        if (message.Attachment?.AlbumId is not long albumId)
        {
            return inbox;
        }

        IReadOnlyList<GroupMessage> history = _history.FindLoadedMessages(message.GroupId) ?? [];
        GroupMessage[] album =
            [.. history.Where(x => x.AuthorId == message.AuthorId && x.Attachment?.AlbumId == albumId)];
        return inbox with
        {
            AlbumImageIds = FindIds(album, message, AttachmentKind.Image),
            AlbumFileIds = FindIds(album, message, AttachmentKind.File),
        };
    }

    private static long[]? FindIds(GroupMessage[] album, GroupMessage message, AttachmentKind kind)
    {
        long[] ids = [.. album.Where(x => x.Attachment?.Kind == kind).Select(x => x.Id).Order()];
        bool hasOthers = ids.Any(x => x != message.Id);
        return hasOthers ? ids : null;
    }
}
