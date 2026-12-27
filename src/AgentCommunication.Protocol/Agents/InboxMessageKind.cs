namespace AgentCommunication.Protocol.Agents;

/// <summary>Чому повідомлення адресовано саме цьому чату.</summary>
public enum InboxMessageKind
{
    None = 0,
    ReplyToClaim = 1,
    Task = 2,
    OverlappingClaim = 3,
    ReplyToMessage = 4,
    /// <summary>Людина написала в групу, нікому не адресувавши; отримує оркестратор.</summary>
    PersonMessage = 5,
    /// <summary>Чужа заявка чи закриття без перетину; отримує оркестратор, але чат воно не будить.</summary>
    ClaimNews = 6,
    /// <summary>Власник поставив 👍 чи 👎 на запитання цього чату; повідомлення — саме запитання (X63).</summary>
    OwnerReaction = 7,
}
