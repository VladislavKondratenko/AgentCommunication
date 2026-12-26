using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Host.Features.Claims.Reply;

/// <summary>Надсилає відповідь чату; заявку чи закриття замість відповіді відхиляє IAgentTextBuilder.</summary>
internal interface IReplySender
{
    public ValueTask SendAsync(AgentChat chat, ReplyRequest request, CancellationToken cancellationToken);
}
