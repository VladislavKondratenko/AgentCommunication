namespace AgentCommunication.Telegram.Connection;

/// <summary>Фоновий цикл з'єднання: не більше одного водночас.</summary>
internal interface IConnectionRunner
{
    /// <summary>Замінює поточний цикл новим; кінця входу не чекає.</summary>
    public ValueTask StartAsync(ConnectionPlan plan);
    public ValueTask StopAsync();
}
