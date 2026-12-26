using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Host.Features.Delivery.Inbox;

/// <summary>
/// Додає до повідомлення альбому id усіх зображень цього альбому: підпис має лише одне з них, а решта може нікому не
/// дістатися. Рахується під час читання скриньки, бо решта альбому приходить пізніше за підпис.
/// </summary>
internal interface IAlbumFinder
{
    /// <summary>Без змін, якщо інших зображень немає або історію групи ще не прочитано.</summary>
    public InboxMessage FillImageIds(InboxMessage inbox);
}
