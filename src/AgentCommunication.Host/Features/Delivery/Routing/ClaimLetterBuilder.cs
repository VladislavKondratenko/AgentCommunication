using AgentCommunication.Domain.Claims;
using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Claims.Sending;
using AgentCommunication.Host.Features.Delivery.Inbox;
using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Host.Features.Delivery.Routing;

internal sealed class ClaimLetterBuilder : IClaimLetterBuilder
{
    private readonly ISentMessageLog _sentMessages;
    private readonly IClaimMessageParser _parser;
    private readonly IClaimOverlapFinder _overlapFinder;

    public ClaimLetterBuilder(
        ISentMessageLog sentMessages, IClaimMessageParser parser, IClaimOverlapFinder overlapFinder)
    {
        _sentMessages = sentMessages;
        _parser = parser;
        _overlapFinder = overlapFinder;
    }

    public IReadOnlyList<Letter> BuildLetters(GroupMessage message, RoutingContext context)
    {
        // Автор у всіх чатів власника один, тож власне повідомлення чату впізнаємо за журналом надісланого.
        string? senderId = _sentMessages.FindMessage(message.GroupId, message.Id)?.Chat.SessionId;
        Letter overlap = context.BuildLetter(message, InboxMessageKind.OverlappingClaim) with { SenderId = senderId };
        IReadOnlyList<Letter> overlaps =
        [
            .. FindOverlappingSessions(message, context)
                .Where(x => x != senderId)
                .Select(x => overlap with { SessionId = x }),
        ];
        if (overlaps.Count > 0)
        {
            return overlaps;
        }

        return IsForeignNews(message, context) ? [context.BuildLetter(message, InboxMessageKind.ClaimNews)] : [];
    }

    private bool IsForeignNews(GroupMessage message, RoutingContext context)
    {
        if (message.AuthorId == context.OwnerId)
        {
            return false;
        }

        return _parser.ParseClaim(message.Text) is not null || IsClosing(message, context);
    }

    // Закрити заявку може лише її автор: «Готово» від іншого — звичайна відповідь.
    private bool IsClosing(GroupMessage message, RoutingContext context)
    {
        return _parser.ParseClosing(message.Text) is not ClaimClosingKind.None
            && context.FindReplyTarget(message) is GroupMessage target
            && target.AuthorId == message.AuthorId
            && _parser.ParseClaim(target.Text) is not null;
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
}
