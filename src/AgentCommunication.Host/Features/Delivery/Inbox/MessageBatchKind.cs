namespace AgentCommunication.Host.Features.Delivery.Inbox;

/// <summary>Звідки повідомлення: від цього залежить, чи можуть вони стати новими листами.</summary>
internal enum MessageBatchKind
{
    None = 0,

    /// <summary>Уся історія групи за вікно: чого в ній немає, те видалено.</summary>
    History = 1,
    Added = 2,

    /// <summary>Лише оновлює непрочитане: відредаговане не стає новою задачею.</summary>
    Edited = 3,
}
