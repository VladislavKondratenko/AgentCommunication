using AgentCommunication.Host.Features.Delivery.Handover;
using AgentCommunication.Host.Features.Delivery.Inbox;
using AgentCommunication.Protocol.Versions;
using AgentCommunication.Protocol.Window;
using Microsoft.Extensions.Hosting;

namespace AgentCommunication.Host.Features.Connection.Services;

internal sealed class HostControl : IHostControl
{
    private readonly IHostApplicationLifetime _lifetime;
    private readonly IReachableChats _reachableChats;
    private readonly IChatHandoverStore _handoverStore;
    // Читається на старті: якщо файли замінять під час роботи, пізніше читання дало б уже нову версію.
    private readonly string _startedVersion = ProgramVersion.Current;

    public HostControl(
        IHostApplicationLifetime lifetime, IReachableChats reachableChats, IChatHandoverStore handoverStore)
    {
        _lifetime = lifetime;
        _reachableChats = reachableChats;
        _handoverStore = handoverStore;
    }

    public async ValueTask StopOutdatedAsync(string version, CancellationToken cancellationToken)
    {
        if (version == _startedVersion)
        {
            return;
        }

        IReadOnlyList<ReachableChat> chats = _reachableChats.GetAll();
        await _handoverStore.SaveAsync(chats, cancellationToken);
        _lifetime.StopApplication();
    }
}
