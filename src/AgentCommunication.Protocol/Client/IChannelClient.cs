using AgentCommunication.Protocol.Channel;

namespace AgentCommunication.Protocol.Client;

/// <summary>Один запит до фонового процесу. Запит ніколи не повторюється: дія могла вже виконатися (A13).</summary>
internal interface IChannelClient
{
    public ValueTask ExecuteAsync(ProtocolMethod method, CancellationToken cancellationToken);
    public ValueTask ExecuteAsync<TRequest>(ProtocolMethod method, TRequest request, CancellationToken cancellationToken);
    public ValueTask<TResult> GetAsync<TResult>(ProtocolMethod method, CancellationToken cancellationToken);
    public ValueTask<TResult> GetAsync<TRequest, TResult>(ProtocolMethod method, TRequest request, CancellationToken cancellationToken);
}
