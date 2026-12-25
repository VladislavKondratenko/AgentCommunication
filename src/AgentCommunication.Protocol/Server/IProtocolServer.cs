namespace AgentCommunication.Protocol.Server;

/// <summary>Приймає запити клієнтів каналу й передає їх IAgentHost та IWindowHost.</summary>
public interface IProtocolServer
{
    /// <summary>
    /// Працює до скасування і завершується без винятку; збій каналу — виняток після скасування відкритих запитів.
    /// Викликати лише із замком IHostLock.
    /// </summary>
    public ValueTask RunAsync(CancellationToken cancellationToken);
}
