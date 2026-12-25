using AgentCommunication.Domain.Claims;
using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Delivery.Inbox;
using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Host.Features.Delivery.Routing;

/// <summary>Що треба знати про групу, щоб визначити адресатів її повідомлень.</summary>
internal sealed record class RoutingContext
{
    public required long OwnerId { get; init; }
    public required IReadOnlyList<Claim> ActiveClaims { get; init; }
    /// <summary>Історія групи: з неї видно, хто автор повідомлення, на яке відповіли.</summary>
    public required IReadOnlyList<GroupMessage> History { get; init; }

    public GroupMessage? FindReplyTarget(GroupMessage message)
    {
        return message.ReplyToId is long targetId ? History.FirstOrDefault(x => x.Id == targetId) : null;
    }

    /// <summary>Лист без адресата: його додає той, хто адресата знає.</summary>
    public Letter BuildLetter(GroupMessage message, InboxMessageKind kind)
    {
        InboxMessage content = new()
        {
            Kind = kind,
            Message = message,
            IsFromOwner = message.AuthorId == OwnerId,
        };
        return new() { GroupId = message.GroupId, Content = content };
    }
}
