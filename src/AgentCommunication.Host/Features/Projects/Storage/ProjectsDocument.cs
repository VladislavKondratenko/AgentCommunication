namespace AgentCommunication.Host.Features.Projects.Storage;

/// <summary>Вміст файлу проєктів; формат не виходить за межі сховища (A3).</summary>
internal sealed record class ProjectsDocument
{
    public required IReadOnlyList<ProjectSettings> Projects { get; init; }
}
