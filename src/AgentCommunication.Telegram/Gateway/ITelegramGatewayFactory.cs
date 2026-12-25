namespace AgentCommunication.Telegram.Gateway;

/// <summary>Створює з'єднання; у тестах підміняється дублером, тож справжнього Telegram вони не торкаються (T5).</summary>
internal interface ITelegramGatewayFactory
{
    public ITelegramGateway Create(GatewayRequest request);
}
