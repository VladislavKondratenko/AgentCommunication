using AgentCommunication.Domain.Connection;
using AgentCommunication.Domain.Projects;

namespace AgentCommunication.Protocol.Window;

/// <summary>Дії, доступні лише людині у вікні.</summary>
public interface IWindowHost
{
    public ValueTask<ConnectionStatus> GetConnectionAsync(CancellationToken cancellationToken);
    public ValueTask StartLoginAsync(ApiKey key, CancellationToken cancellationToken);
    public ValueTask ResetLoginAsync(CancellationToken cancellationToken);
    public ValueTask SubmitLoginAnswerAsync(LoginAnswer answer, CancellationToken cancellationToken);
    public ValueTask CloseSessionAsync(CancellationToken cancellationToken);
    public ValueTask<IReadOnlyList<GroupSummary>> GetGroupsAsync(CancellationToken cancellationToken);
    /// <summary>Перетворює звичайну групу на супергрупу й повертає її; зворотної дії немає (X34).</summary>
    public ValueTask<GroupSummary> ConvertGroupAsync(long groupId, CancellationToken cancellationToken);
    public ValueTask<IReadOnlyList<ProjectSummary>> GetProjectsAsync(CancellationToken cancellationToken);
    public ValueTask<RepositoryInfo> GetRepositoryAsync(string folder, CancellationToken cancellationToken);
    public ValueTask AddProjectAsync(NewProject project, CancellationToken cancellationToken);
    public ValueTask UpdateProjectAsync(ProjectChange change, CancellationToken cancellationToken);
    public ValueTask AddExtraForTodayAsync(string repositoryName, CancellationToken cancellationToken);
    public ValueTask RemoveProjectAsync(string repositoryName, CancellationToken cancellationToken);
    public ValueTask UpdatePauseForAllAsync(bool isPaused, CancellationToken cancellationToken);
}
