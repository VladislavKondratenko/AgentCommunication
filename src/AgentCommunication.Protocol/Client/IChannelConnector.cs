namespace AgentCommunication.Protocol.Client;

/// <summary>З'єднання з фоновим процесом; піднімає його, якщо він не запущений.</summary>
internal interface IChannelConnector
{
    public ValueTask<Stream> OpenAsync(CancellationToken cancellationToken);
}
