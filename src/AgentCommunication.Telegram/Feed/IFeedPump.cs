using AgentCommunication.Telegram.Gateway;

namespace AgentCommunication.Telegram.Feed;

/// <summary>Переносить події одного з'єднання в стрічку; позиції груп пам'ятає між з'єднаннями.</summary>
internal interface IFeedPump
{
    /// <summary>Працює, доки з'єднання живе; втрата — GatewayException.</summary>
    public ValueTask RunAsync(ITelegramGateway gateway, CancellationToken cancellationToken);
}
