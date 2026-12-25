using AgentCommunication.Host.Features.Claims;

namespace AgentCommunication.Host.Features.Delivery.Inbox;

/// <summary>Чат просить роль оркестратора своєї групи (X44).</summary>
internal sealed record class OrchestratorAppointment
{
    public required AgentChat Chat { get; init; }
    public required bool IsReplacing { get; init; }
}
