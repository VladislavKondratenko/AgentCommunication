using AgentCommunication.Protocol.Channel;
using AgentCommunication.Protocol.Window;

namespace AgentCommunication.Protocol.Client;

internal sealed class HostControlClient : IHostControl
{
    private readonly IChannelClient _client;

    public HostControlClient(IChannelClient client)
    {
        _client = client;
    }

    public ValueTask StopOutdatedAsync(string version, CancellationToken cancellationToken)
    {
        return _client.ExecuteAsync(ProtocolMethod.StopOutdated, version, cancellationToken);
    }
}
