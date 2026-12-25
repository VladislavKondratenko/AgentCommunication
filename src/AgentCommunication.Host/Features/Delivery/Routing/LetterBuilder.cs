using AgentCommunication.Domain.Claims;
using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Claims.Sending;
using AgentCommunication.Host.Features.Delivery.Inbox;
using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Host.Features.Delivery.Routing;

internal sealed class LetterBuilder : ILetterBuilder
{
    private readonly ISentMessageLog _sentMessages;
    private readonly ITaskMessageParser _taskParser;
    private readonly IClaimOverlapFinder _overlapFinder;

    public LetterBuilder(
        ISentMessageLog sentMessages, ITaskMessageParser taskParser, IClaimOverlapFinder overlapFinder)
    {
        _sentMessages = sentMessages;
        _taskParser = taskParser;
        _overlapFinder = overlapFinder;
    }

    public IReadOnlyList<Letter> BuildLetters(GroupMessage message, RoutingContext context)
    {
        SentMessage? target = FindReplyTarget(message);
        if (_taskParser.Parse(message) is not null)
        {
            Letter task = BuildLetter(message, InboxMessageKind.Task, context);
            return [task with { SessionId = target?.Chat.SessionId }];
        }

        // Автор у всіх чатів власника один, тож власне повідомлення чату впізнаємо за журналом надісланого.
        string? senderId = _sentMessages.FindMessage(message.GroupId, message.Id)?.Chat.SessionId;
        if (target is not null)
        {
            InboxMessageKind kind = target.Kind is SentMessageKind.Claim
                ? InboxMessageKind.ReplyToClaim
                : InboxMessageKind.ReplyToMessage;
            Letter reply = BuildLetter(message, kind, context);
            string recipientId = target.Chat.SessionId;
            return recipientId == senderId ? [] : [reply with { SessionId = recipientId }];
        }

        Letter overlap = BuildLetter(message, InboxMessageKind.OverlappingClaim, context);
        IEnumerable<string> recipientIds = FindOverlappingSessions(message, context).Where(x => x != senderId);
        return [.. recipientIds.Select(x => overlap with { SessionId = x })];
    }

    private SentMessage? FindReplyTarget(GroupMessage message)
    {
        return message.ReplyToId is long targetId
            ? _sentMessages.FindMessage(message.GroupId, targetId)
            : null;
    }

    private IEnumerable<string> FindOverlappingSessions(GroupMessage message, RoutingContext context)
    {
        Claim? newClaim = context.ActiveClaims.FirstOrDefault(x => x.Id == message.Id);
        if (newClaim is null)
        {
            return [];
        }

        // Про раніші чужі заявки чат дізнався, коли подавав свою, тож новина — лише пізніша за неї.
        IReadOnlyList<Claim> earlierClaims = [.. context.ActiveClaims.Where(x => x.Id < newClaim.Id)];
        IReadOnlyList<ClaimOverlap> overlaps = _overlapFinder.Find(newClaim.Details, earlierClaims);
        HashSet<long> overlappingIds = [.. overlaps.Select(x => x.Other.Id)];
        return _sentMessages.FindClaims(message.GroupId)
            .Where(x => overlappingIds.Contains(x.MessageId))
            .Select(x => x.Chat.SessionId)
            .Distinct()
            .Order(StringComparer.Ordinal);
    }

    private static Letter BuildLetter(GroupMessage message, InboxMessageKind kind, RoutingContext context)
    {
        InboxMessage content = new()
        {
            Kind = kind,
            Message = message,
            IsFromOwner = message.AuthorId == context.OwnerId,
        };
        return new() { GroupId = message.GroupId, Content = content };
    }
}
