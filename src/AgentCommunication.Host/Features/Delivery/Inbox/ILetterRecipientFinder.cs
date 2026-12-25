namespace AgentCommunication.Host.Features.Delivery.Inbox;

/// <summary>
/// Чий лист саме зараз (X44). Адресат не записується, а щоразу визначається: він залежить від досяжності чатів, а заміна
/// оркестратора одразу передає новому все непрочитане.
/// </summary>
internal interface ILetterRecipientFinder
{
    /// <summary><c>null</c> — нічий: задача в черзі групи без оркестратора.</summary>
    public string? FindRecipientId(DeliveryState state, Letter letter);
}
