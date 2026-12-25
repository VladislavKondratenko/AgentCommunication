using AgentCommunication.Host.Features.Claims;
using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Host.Features.Delivery.Agents;

/// <summary>За текою чату Claude знаходить проєкт, а отже й групу.</summary>
internal interface IAgentChatFinder
{
    /// <summary>Тека поза проєктами — помилка ProjectNotFound.</summary>
    public ValueTask<AgentChat> GetChatAsync(AgentSession session, CancellationToken cancellationToken);
    public ValueTask<AgentChat?> FindChatAsync(AgentSession session, CancellationToken cancellationToken);
}
