namespace AgentCommunication.Domain.Errors;

/// <summary>Порушення правила утиліти; текст призначено людині й агенту, секретів у ньому немає.</summary>
public sealed class DomainException(ErrorCode code, string message) : Exception(message)
{
    public ErrorCode Code { get; } = code;
    /// <summary>Скільки чекати за вимогою Telegram (A13); лише в межах процесу, клієнтам каналу не передається.</summary>
    public TimeSpan? RetryAfter { get; init; }
}
