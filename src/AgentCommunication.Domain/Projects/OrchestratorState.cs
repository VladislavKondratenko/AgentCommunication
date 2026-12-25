namespace AgentCommunication.Domain.Projects;

/// <summary>Чи є в проєкті чат-оркестратор на цьому комп'ютері (X44).</summary>
public enum OrchestratorState
{
    None = 0,
    Reachable = 1,
    /// <summary>Призначений, але чат закрито: задачі чекають на нього.</summary>
    Unreachable = 2,
}
