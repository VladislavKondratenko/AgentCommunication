namespace AgentCommunication.Telegram.Connection;

/// <summary>Одне з'єднання від створення до втрати.</summary>
internal interface IConnectionSession
{
    public ValueTask<ConnectionEnd> RunAsync(ConnectionPlan plan, CancellationToken cancellationToken);
}
