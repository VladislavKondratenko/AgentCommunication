using AgentCommunication.Host.Features.Claims;
using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Host.Features.Delivery.Inbox;

/// <summary>Чат, якому можна подати сигнал (X43). Канал містить токен, тож запис лежить лише в пам'яті,
/// а на час оновлення — у зашифрованому файлі (A10, X55).</summary>
internal sealed record class ReachableChat
{
    public required AgentChat Chat { get; init; }
    public required SessionLink Link { get; init; }
    public required DateTimeOffset LastSeenAt { get; init; }
    /// <summary>Скільки разів поспіль канал не відповів.</summary>
    public int FailureCount { get; init; }
}
