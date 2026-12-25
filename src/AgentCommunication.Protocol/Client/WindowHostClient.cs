using AgentCommunication.Domain.Connection;
using AgentCommunication.Domain.Projects;
using AgentCommunication.Protocol.Channel;
using AgentCommunication.Protocol.Window;

namespace AgentCommunication.Protocol.Client;

internal sealed class WindowHostClient : IWindowHost
{
    private readonly IChannelClient _client;

    public WindowHostClient(IChannelClient client)
    {
        _client = client;
    }

    public ValueTask<ConnectionStatus> GetConnectionAsync(CancellationToken cancellationToken)
    {
        return _client.GetAsync<ConnectionStatus>(ProtocolMethod.GetConnection, cancellationToken);
    }

    public ValueTask StartLoginAsync(ApiKey key, CancellationToken cancellationToken)
    {
        return _client.ExecuteAsync(ProtocolMethod.StartLogin, key, cancellationToken);
    }

    public ValueTask ResetLoginAsync(CancellationToken cancellationToken)
    {
        return _client.ExecuteAsync(ProtocolMethod.ResetLogin, cancellationToken);
    }

    public ValueTask SubmitLoginAnswerAsync(LoginAnswer answer, CancellationToken cancellationToken)
    {
        return _client.ExecuteAsync(ProtocolMethod.SubmitLoginAnswer, answer, cancellationToken);
    }

    public ValueTask CloseSessionAsync(CancellationToken cancellationToken)
    {
        return _client.ExecuteAsync(ProtocolMethod.CloseSession, cancellationToken);
    }

    public ValueTask<IReadOnlyList<GroupSummary>> GetGroupsAsync(CancellationToken cancellationToken)
    {
        return _client.GetAsync<IReadOnlyList<GroupSummary>>(ProtocolMethod.GetGroups, cancellationToken);
    }

    public ValueTask<GroupSummary> ConvertGroupAsync(long groupId, CancellationToken cancellationToken)
    {
        return _client.GetAsync<long, GroupSummary>(ProtocolMethod.ConvertGroup, groupId, cancellationToken);
    }

    public ValueTask<IReadOnlyList<ProjectSummary>> GetProjectsAsync(CancellationToken cancellationToken)
    {
        return _client.GetAsync<IReadOnlyList<ProjectSummary>>(ProtocolMethod.GetProjects, cancellationToken);
    }

    public ValueTask<RepositoryInfo> GetRepositoryAsync(string folder, CancellationToken cancellationToken)
    {
        return _client.GetAsync<string, RepositoryInfo>(ProtocolMethod.GetRepository, folder, cancellationToken);
    }

    public ValueTask AddProjectAsync(NewProject project, CancellationToken cancellationToken)
    {
        return _client.ExecuteAsync(ProtocolMethod.AddProject, project, cancellationToken);
    }

    public ValueTask UpdateProjectAsync(ProjectChange change, CancellationToken cancellationToken)
    {
        return _client.ExecuteAsync(ProtocolMethod.UpdateProject, change, cancellationToken);
    }

    public ValueTask AddExtraForTodayAsync(string repositoryName, CancellationToken cancellationToken)
    {
        return _client.ExecuteAsync(ProtocolMethod.AddExtraForToday, repositoryName, cancellationToken);
    }

    public ValueTask RemoveProjectAsync(string repositoryName, CancellationToken cancellationToken)
    {
        return _client.ExecuteAsync(ProtocolMethod.RemoveProject, repositoryName, cancellationToken);
    }

    public ValueTask UpdatePauseForAllAsync(bool isPaused, CancellationToken cancellationToken)
    {
        return _client.ExecuteAsync(ProtocolMethod.UpdatePauseForAll, isPaused, cancellationToken);
    }
}
