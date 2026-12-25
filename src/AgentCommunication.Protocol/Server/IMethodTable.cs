using System.Text.Json;
using AgentCommunication.Protocol.Channel;

namespace AgentCommunication.Protocol.Server;

/// <summary>Явний перелік дій, які можна викликати через канал (S31).</summary>
internal interface IMethodTable
{
    public ValueTask<JsonElement?> InvokeAsync(ChannelRequest request, CancellationToken cancellationToken);
}
