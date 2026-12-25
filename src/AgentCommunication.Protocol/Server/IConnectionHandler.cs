namespace AgentCommunication.Protocol.Server;

/// <summary>Обслуговує одне з'єднання: один запит, одна відповідь.</summary>
internal interface IConnectionHandler
{
    public ValueTask RunAsync(Stream connection, CancellationToken cancellationToken);
}
