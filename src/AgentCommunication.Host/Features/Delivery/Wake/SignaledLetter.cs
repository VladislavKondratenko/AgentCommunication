using AgentCommunication.Host.Features.Claims;
using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Host.Features.Delivery.Wake;

/// <summary>
/// Лист, про який чатові вже сигналили. Канал — частина ключа: чат, відкритий знову, має новий канал, а сигнал у старий
/// зник разом із ним.
/// </summary>
internal sealed record class SignaledLetter
{
    public required AgentChat Chat { get; init; }
    public required SessionLink Link { get; init; }
    public required long MessageId { get; init; }
}
