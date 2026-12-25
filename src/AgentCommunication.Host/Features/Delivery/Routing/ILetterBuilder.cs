using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Delivery.Inbox;

namespace AgentCommunication.Host.Features.Delivery.Routing;

/// <summary>
/// Кому з агентів повідомлення (X23): задача — одному чатові проєкту, якого обирає скринька, а якщо нею відповіли на
/// повідомлення чату, то передусім йому; інша відповідь — чатові, на чию заявку чи повідомлення; нова заявка — чатам, з
/// чиїми вона перетинається. Решта — нікому.
/// </summary>
internal interface ILetterBuilder
{
    public IReadOnlyList<Letter> BuildLetters(GroupMessage message, RoutingContext context);
}
