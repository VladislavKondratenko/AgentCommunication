using AgentCommunication.Host.Features.Claims;

namespace AgentCommunication.Host.Features.Delivery.Inbox;

/// <summary>
/// Одне очікування чату. Клас, а не запис: той самий чат може чекати двічі, і кінець одного очікування не скасовує
/// другого.
/// </summary>
internal sealed class WaitingSeat
{
    public required AgentChat Chat { get; init; }
}
