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

    public InboxMessage FillImageIds(InboxMessage inbox)
    {
        GroupMessage message = inbox.Message;
        if (message.Attachment?.AlbumId is not long albumId)
        {
            return inbox;
        }

        IReadOnlyList<GroupMessage> history = _history.FindLoadedMessages(message.GroupId) ?? [];
        long[] imageIds =
        [
            .. history
                .Where(x => x.AuthorId == message.AuthorId)
                .Where(x => x.Attachment is { Kind: AttachmentKind.Image } image && image.AlbumId == albumId)
                .Select(x => x.Id)
                .Order(),
        ];
        bool hasOthers = imageIds.Any(x => x != message.Id);
        return hasOthers ? inbox with { AlbumImageIds = imageIds } : inbox;
    }
}
