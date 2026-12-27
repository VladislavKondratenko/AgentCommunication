using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Host.Features.Delivery.Inbox;

/// <summary>
/// Додає до повідомлення альбому id усіх зображень і файлів цього альбому: підпис має лише одне з них, а решта може нікому не
/// дістатися. Рахується під час читання скриньки, бо решта альбому приходить пізніше за підпис.
/// </summary>
internal interface IAlbumFinder
{
    /// <summary>Без змін, якщо інших вкладень немає або історію групи ще не прочитано.</summary>
    public InboxMessage FillAlbumIds(InboxMessage inbox);
}
