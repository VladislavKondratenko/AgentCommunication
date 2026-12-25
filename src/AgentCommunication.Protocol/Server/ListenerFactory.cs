using System.IO.Pipes;
using AgentCommunication.Protocol.Channel;

namespace AgentCommunication.Protocol.Server;

internal sealed class ListenerFactory : IListenerFactory
{
    private const PipeOptions ServerOptions = PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly;

    private readonly ChannelOptions _options;

    public ListenerFactory(ChannelOptions options)
    {
        _options = options;
    }

    public NamedPipeServerStream CreateListener()
    {
        return new NamedPipeServerStream(
            _options.PipeName,
            PipeDirection.InOut,
            NamedPipeServerStream.MaxAllowedServerInstances,
            PipeTransmissionMode.Byte,
            ServerOptions);
    }
}
