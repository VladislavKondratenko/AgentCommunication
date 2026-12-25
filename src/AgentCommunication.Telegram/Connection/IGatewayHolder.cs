using AgentCommunication.Telegram.Gateway;

namespace AgentCommunication.Telegram.Connection;

/// <summary>Робоче з'єднання, якщо воно зараз є.</summary>
internal interface IGatewayHolder
{
    public ITelegramGateway? Current { get; }
    public void SetCurrent(ITelegramGateway gateway);
    public void ClearCurrent();
}
