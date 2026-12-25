using AgentCommunication.Host.Features.Claims;
using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Host.Features.Delivery.Inbox;

internal sealed class LetterRecipientFinder : ILetterRecipientFinder
{
    private readonly IReachableChats _reachableChats;
    private readonly TimeProvider _timeProvider;

    public LetterRecipientFinder(IReachableChats reachableChats, TimeProvider timeProvider)
    {
        _reachableChats = reachableChats;
        _timeProvider = timeProvider;
    }

    public string? FindRecipientId(DeliveryState state, Letter letter)
    {
        string? orchestratorId = state.FindOrchestrator(letter.GroupId)?.SessionId;
        // Власного повідомлення оркестратор не отримує, навіть якщо його адресата вже закрито.
        if (orchestratorId is null || orchestratorId == letter.SenderId)
        {
            return letter.SessionId;
        }

        return HasOwnRecipient(state, letter) ? letter.SessionId : orchestratorId;
    }

    private bool HasOwnRecipient(DeliveryState state, Letter letter)
    {
        if (letter.SessionId is not string sessionId)
        {
            return false;
        }

        AgentChat recipient = new() { SessionId = sessionId, GroupId = letter.GroupId };
        bool isReachable = _reachableChats.IsReachable(recipient);
        return letter.Content.Kind is InboxMessageKind.Task
            ? isReachable && letter.IsFromQueue is false
            : isReachable || state.IsSeenRecently(recipient, _timeProvider.GetUtcNow());
    }
}
