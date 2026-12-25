namespace AgentCommunication.Domain.Projects;

/// <summary>Локальний репозиторій: назва з адреси origin однакова в усіх розробників (X20).</summary>
public sealed record class RepositoryInfo
{
    public required string Name { get; init; }
    public required string Folder { get; init; }
}
