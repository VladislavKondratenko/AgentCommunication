using AgentCommunication.Protocol.Window;

namespace AgentCommunication.Host.Features.Projects.Services;

/// <summary>Зміни проєктів, доступні лише людині у вікні (A10).</summary>
internal interface IProjectEditor
{
    public ValueTask AddProjectAsync(NewProject project, CancellationToken cancellationToken);
    public ValueTask UpdateProjectAsync(ProjectChange change, CancellationToken cancellationToken);
    public ValueTask AddExtraForTodayAsync(string repositoryName, CancellationToken cancellationToken);
    public ValueTask RemoveProjectAsync(string repositoryName, CancellationToken cancellationToken);
    public ValueTask UpdatePauseForAllAsync(bool isPaused, CancellationToken cancellationToken);
}
