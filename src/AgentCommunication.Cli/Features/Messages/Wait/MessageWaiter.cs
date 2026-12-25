using AgentCommunication.Cli.Resources;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Cli.Features.Messages.Wait;

internal sealed class MessageWaiter : IMessageWaiter
{
    private readonly IAgentHost _host;

    public MessageWaiter(IAgentHost host)
    {
        _host = host;
    }

    public async ValueTask<IReadOnlyList<InboxMessage>> WaitAsync(AgentSession session, CancellationToken cancellationToken)
    {
        try
        {
            return await _host.WaitMessagesAsync(session, cancellationToken);
        }
        catch (DomainException exception) when (exception.Code is ErrorCode.DeliveryUnknown)
        {
            // Канал не знає, чи дію виконано, але очікування нічого не змінює: для агента це просто втрачений зв'язок.
            throw new DomainException(ErrorCode.HostUnavailable, Texts.WaitConnectionLost);
        }
    }
}
