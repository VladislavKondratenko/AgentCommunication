using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Host.Features.Delivery.Inbox;

/// <summary>
/// Чи вартий лист того, щоб розбудити вільний чат. Кожне пробудження коштує токенів, тож решта листів тихі: чат прочитає
/// їх із наступним ходом (X44).
/// </summary>
internal static class LetterWakeRule
{
    /// <summary>
    /// Адресат — чинний зараз; <c>null</c> — задача в черзі. Чужа задача будить лише той чат, на чиє повідомлення нею
    /// відповіли.
    /// </summary>
    public static bool ShouldWake(Letter letter, string? recipientId)
    {
        bool isFromOwner = letter.Content.IsFromOwner;
        bool isAddressed = letter is { SessionId: not null, IsFromQueue: false } && letter.SessionId == recipientId;
        return letter.Content.Kind switch
        {
            InboxMessageKind.OverlappingClaim => true,
            InboxMessageKind.ReplyToClaim => true,
            InboxMessageKind.ReplyToMessage => true,
            InboxMessageKind.OwnerReaction => true,
            InboxMessageKind.Task => isFromOwner || isAddressed,
            InboxMessageKind.PersonMessage => isFromOwner,
            _ => false,
        };
    }
}
