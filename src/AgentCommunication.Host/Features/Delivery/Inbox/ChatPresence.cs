using AgentCommunication.Host.Features.Claims;

namespace AgentCommunication.Host.Features.Delivery.Inbox;

/// <summary>Коли чат востаннє звертався до утиліти.</summary>
internal sealed record class ChatPresence
{
    public required AgentChat Chat { get; init; }
    public required DateTimeOffset LastSeenAt { get; init; }
}
