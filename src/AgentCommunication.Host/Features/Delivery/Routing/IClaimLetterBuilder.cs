using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Delivery.Inbox;

namespace AgentCommunication.Host.Features.Delivery.Routing;

/// <summary>
/// Листи про заявку чи закриття: чатам, з чиїми заявками вона перетинається, а якщо таких немає і автор інший — новина
/// для оркестратора (X44).
/// </summary>
internal interface IClaimLetterBuilder
{
    public IReadOnlyList<Letter> BuildLetters(GroupMessage message, RoutingContext context);
}
