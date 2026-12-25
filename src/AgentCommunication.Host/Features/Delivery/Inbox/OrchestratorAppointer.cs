using AgentCommunication.Domain.Errors;
using AgentCommunication.Host.Features.Claims;
using AgentCommunication.Host.Resources;

namespace AgentCommunication.Host.Features.Delivery.Inbox;

internal sealed class OrchestratorAppointer : IOrchestratorAppointer
{
    private readonly IReachableChats _reachableChats;
    private readonly TimeProvider _timeProvider;

    public OrchestratorAppointer(IReachableChats reachableChats, TimeProvider timeProvider)
    {
        _reachableChats = reachableChats;
        _timeProvider = timeProvider;
    }

    public DeliveryState SetOrchestrator(DeliveryState state, OrchestratorAppointment appointment)
    {
        AgentChat chat = appointment.Chat;
        AgentChat? current = state.FindOrchestrator(chat.GroupId);
        if (current == chat)
        {
            return state;
        }

        if (current is not null && appointment.IsReplacing is false && IsTaken(state, current, chat))
        {
            throw new DomainException(ErrorCode.OrchestratorTaken, Texts.Delivery_OrchestratorTaken);
        }

        return state with
        {
            Orchestrators = [.. state.Orchestrators.Where(x => x.GroupId != chat.GroupId), chat],
        };
    }

    // Після /clear старий чат бачили щойно, але його вже немає: роль просить той самий процес Claude Code.
    private bool IsTaken(DeliveryState state, AgentChat current, AgentChat chat)
    {
        if (_reachableChats.IsSuccessor(current, chat))
        {
            return false;
        }

        return _reachableChats.IsReachable(current) || state.IsSeenRecently(current, _timeProvider.GetUtcNow());
    }
}
