using AgentCommunication.Host.Features.Delivery.Inbox;

namespace AgentCommunication.Host.Features.Delivery.Wake;

/// <summary>Один сигнал чатові про всі листи, про які він ще не знає.</summary>
internal sealed record class WakeSignal
{
    public required ReachableChat Recipient { get; init; }
    public required IReadOnlyList<long> MessageIds { get; init; }
}
