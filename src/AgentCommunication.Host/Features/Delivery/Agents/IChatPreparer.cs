using AgentCommunication.Host.Features.Claims;
using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Host.Features.Delivery.Agents;

/// <summary>Визначає, який чат звернувся, і запам'ятовує звернення.</summary>
internal interface IChatPreparer
{
    /// <summary>Чат сеансу; з'єднання з Telegram не потрібне.</summary>
    public ValueTask<AgentChat> GetChatAsync(AgentSession session, CancellationToken cancellationToken);

    /// <summary>Те саме, але чекає на з'єднання: дія чату потребує Telegram.</summary>
    public ValueTask<AgentChat> PrepareChatAsync(AgentSession session, CancellationToken cancellationToken);
}
