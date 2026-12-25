using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Cli.Features.Messages.Wait;

/// <summary>Чекає повідомлень для чату; розірваний зв'язок — DomainException з HostUnavailable.</summary>
internal interface IMessageWaiter
{
    public ValueTask<IReadOnlyList<InboxMessage>> WaitAsync(AgentSession session, CancellationToken cancellationToken);
}
