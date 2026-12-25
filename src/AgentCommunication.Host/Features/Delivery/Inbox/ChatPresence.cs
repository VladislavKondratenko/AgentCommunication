using AgentCommunication.Host.Features.Claims;

namespace AgentCommunication.Host.Features.Delivery.Inbox;

/// <summary>Коли чат востаннє звертався до утиліти.</summary>
internal sealed record class ChatPresence
{
    // Чат без каналу звертається лише під час роботи: стільки тиші ще не означає, що його закрито (X44).
    private static readonly TimeSpan SilencePeriod = TimeSpan.FromMinutes(15);

    public required AgentChat Chat { get; init; }
    public required DateTimeOffset LastSeenAt { get; init; }

    public bool IsRecent(DateTimeOffset now)
    {
        return now - LastSeenAt <= SilencePeriod;
    }
}
