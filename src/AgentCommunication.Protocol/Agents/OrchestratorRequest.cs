namespace AgentCommunication.Protocol.Agents;

/// <summary>Чат каже, що він оркестратор проєкту: задачі й повідомлення без адресата йдуть йому (X44).</summary>
public sealed record class OrchestratorRequest
{
    public required AgentSession Session { get; init; }
    /// <summary>Замінити оркестратора, який зараз на зв'язку; без цього — відмова OrchestratorTaken.</summary>
    public required bool IsReplacing { get; init; }
}
