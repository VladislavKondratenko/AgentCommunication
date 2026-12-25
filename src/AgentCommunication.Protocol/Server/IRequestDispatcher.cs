using AgentCommunication.Protocol.Channel;

namespace AgentCommunication.Protocol.Server;

/// <summary>Виконує запит і перетворює будь-який збій на відповідь, щоб він не зупинив сервер.</summary>
internal interface IRequestDispatcher
{
    public ValueTask<ChannelResponse> DispatchAsync(byte[] requestLine, CancellationToken cancellationToken);
}
