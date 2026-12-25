namespace AgentCommunication.Host.Features.Delivery.Inbox;

/// <summary>Що чат має прочитати раніше, коли все одразу не вміщується: менше значення — раніше.</summary>
internal enum LetterPriority
{
    None = 0,
    Task = 1,

    /// <summary>Відповіді й перетини: на них хтось чекає.</summary>
    Dialog = 2,
    PersonMessage = 3,
    ClaimNews = 4,
}
