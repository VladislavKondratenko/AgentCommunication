namespace AgentCommunication.Protocol.Server;

/// <summary>Гарантія, що з текою даних працює один Host.</summary>
public interface IHostLock
{
    /// <summary>
    /// Замок, який звільняється разом із поверненим об'єктом; null — його тримає інший Host, і цей процес має завершитися.
    /// Звільняти після закриття з'єднання з Telegram: сесію можна відкрити лише раз.
    /// </summary>
    public IDisposable? TryAcquire();
}
