namespace AgentCommunication.Domain.Claims;

/// <summary>Що саме спільне у двох заявок (X9).</summary>
public enum OverlapKind
{
    None = 0,
    File = 1,
    Contract = 2,
    Decision = 3,
    RoadmapItem = 4,
}
