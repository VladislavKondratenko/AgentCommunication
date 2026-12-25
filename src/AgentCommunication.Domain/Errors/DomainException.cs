namespace AgentCommunication.Domain.Errors;

/// <summary>Порушення правила утиліти; текст призначено людині й агенту, секретів у ньому немає.</summary>
public sealed class DomainException(ErrorCode code, string message) : Exception(message)
{
    public ErrorCode Code { get; } = code;
}
