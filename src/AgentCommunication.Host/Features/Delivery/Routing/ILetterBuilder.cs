using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Delivery.Inbox;

namespace AgentCommunication.Host.Features.Delivery.Routing;

/// <summary>
/// Кому з агентів повідомлення (X23, X44): задача — одному чатові проєкту, якого обирає скринька, а якщо нею відповіли на
/// повідомлення чату, то передусім йому; інша відповідь — чатові, на чию заявку чи повідомлення; чужа заявка — чатам, з
/// чиїми вона перетинається. Чужі заявки й закриття без перетину, людські повідомлення без адресата й відповіді власникові,
/// чат якого невідомий, — листи без адресата для оркестратора. Решта, зокрема вкладення
/// без тексту, крім зображень і голосових (X52), — нікому.
/// </summary>
internal interface ILetterBuilder
{
    public IReadOnlyList<Letter> BuildLetters(GroupMessage message, RoutingContext context);
}
