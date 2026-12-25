namespace AgentCommunication.Domain.Connection;

/// <summary>Що саме людина ввела у вікні під час входу.</summary>
public enum LoginAnswerKind
{
    None = 0,
    Phone = 1,
    Code = 2,
    Password = 3,
}
