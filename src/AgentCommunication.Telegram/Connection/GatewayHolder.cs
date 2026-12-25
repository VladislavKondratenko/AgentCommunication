using AgentCommunication.Telegram.Gateway;

namespace AgentCommunication.Telegram.Connection;

internal sealed class GatewayHolder : IGatewayHolder
{
    private volatile ITelegramGateway? _current;

    public ITelegramGateway? Current => _current;

    public void SetCurrent(ITelegramGateway gateway)
    {
        _current = gateway;
    }

    public void ClearCurrent()
    {
        _current = null;
    }
}
