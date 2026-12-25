namespace AgentCommunication.Protocol.Updates;

/// <summary>
/// Нова версія, яку знайшло вікно: інші програми утиліти дізнаються про неї звідси, а в мережу самі не ходять (X51).
/// </summary>
public interface IVersionNews
{
    /// <summary>Null — новішої версії немає або про неї ще невідомо.</summary>
    public string? FindNewVersion();

    /// <summary>Null — новішої версії немає.</summary>
    public ValueTask SaveAsync(string? newVersion, CancellationToken cancellationToken);
}
