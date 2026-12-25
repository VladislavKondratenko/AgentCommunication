using AgentCommunication.Domain.Connection;
using AgentCommunication.Domain.Projects;

namespace AgentCommunication.Desktop.Features.Shared.Hosting;

/// <summary>Одне опитування фонового процесу. ErrorText — процес не відповів, решта полів тоді порожня.</summary>
internal sealed record class HostSnapshot
{
    public ConnectionStatus? Connection { get; init; }
    public IReadOnlyList<ProjectSummary> Projects { get; init; } = [];
    public string? ErrorText { get; init; }
    public bool IsEveryProjectPaused => Projects.Count > 0 && Projects.All(project => project.IsPaused);
}
