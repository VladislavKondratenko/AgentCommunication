namespace AgentCommunication.Protocol.Window;

/// <summary>Життя самого фонового процесу; агентам недоступне.</summary>
public interface IHostControl
{
    /// <summary>
    /// Зупиняє фоновий процес, якщо його версія не та, що у version (X42); нову версію підніме перше ж звернення.
    /// </summary>
    public ValueTask StopOutdatedAsync(string version, CancellationToken cancellationToken);
}
