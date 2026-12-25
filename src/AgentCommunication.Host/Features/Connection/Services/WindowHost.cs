using AgentCommunication.Domain.Connection;
using AgentCommunication.Domain.Projects;
using AgentCommunication.Host.Features.Delivery.Inbox;
using AgentCommunication.Host.Features.Projects.Repositories;
using AgentCommunication.Host.Features.Projects.Services;
using AgentCommunication.Protocol.Window;
using AgentCommunication.Telegram;

namespace AgentCommunication.Host.Features.Connection.Services;

internal sealed class WindowHost : IWindowHost
{
    private readonly ITelegramConnection _connection;
    private readonly IGroupDirectory _groupDirectory;
    private readonly IGroupConverter _groupConverter;
    private readonly IRepositoryReader _repositoryReader;
    private readonly IProjectRegistry _projectRegistry;
    private readonly IProjectEditor _projectEditor;
    private readonly IWaitingRoom _waitingRoom;

    public WindowHost(
        ITelegramConnection connection,
        IGroupDirectory groupDirectory,
        IGroupConverter groupConverter,
        IRepositoryReader repositoryReader,
        IProjectRegistry projectRegistry,
        IProjectEditor projectEditor,
        IWaitingRoom waitingRoom)
    {
        _connection = connection;
        _groupDirectory = groupDirectory;
        _groupConverter = groupConverter;
        _repositoryReader = repositoryReader;
        _projectRegistry = projectRegistry;
        _projectEditor = projectEditor;
        _waitingRoom = waitingRoom;
    }

    public ValueTask<ConnectionStatus> GetConnectionAsync(CancellationToken cancellationToken) =>
        ValueTask.FromResult(_connection.Status);
    public ValueTask StartLoginAsync(ApiKey key, CancellationToken cancellationToken) =>
        _connection.StartLoginAsync(key, cancellationToken);
    public ValueTask ResetLoginAsync(CancellationToken cancellationToken) =>
        _connection.ResetLoginAsync(cancellationToken);
    public ValueTask SubmitLoginAnswerAsync(LoginAnswer answer, CancellationToken cancellationToken) =>
        _connection.SubmitAnswerAsync(answer, cancellationToken);
    public ValueTask CloseSessionAsync(CancellationToken cancellationToken) =>
        _connection.CloseSessionAsync(cancellationToken);
    public ValueTask<IReadOnlyList<GroupSummary>> GetGroupsAsync(CancellationToken cancellationToken) =>
        _groupDirectory.GetGroupsAsync(cancellationToken);
    public ValueTask<GroupSummary> ConvertGroupAsync(long groupId, CancellationToken cancellationToken) =>
        _groupConverter.ConvertGroupAsync(groupId, cancellationToken);

    public async ValueTask<IReadOnlyList<ProjectSummary>> GetProjectsAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<ProjectSummary> projects = await _projectRegistry.GetAllWithHooksAsync(cancellationToken);
        return [.. projects.Select(x => x with { ListenerCount = _waitingRoom.CountChats(x.GroupId) })];
    }

    public ValueTask<RepositoryInfo> GetRepositoryAsync(string folder, CancellationToken cancellationToken) =>
        _repositoryReader.GetRepositoryAsync(folder, cancellationToken);
    public ValueTask AddProjectAsync(NewProject project, CancellationToken cancellationToken) =>
        _projectEditor.AddProjectAsync(project, cancellationToken);
    public ValueTask UpdateProjectAsync(ProjectChange change, CancellationToken cancellationToken) =>
        _projectEditor.UpdateProjectAsync(change, cancellationToken);
    public ValueTask AddExtraForTodayAsync(string repositoryName, CancellationToken cancellationToken) =>
        _projectEditor.AddExtraForTodayAsync(repositoryName, cancellationToken);
    public ValueTask RemoveProjectAsync(string repositoryName, CancellationToken cancellationToken) =>
        _projectEditor.RemoveProjectAsync(repositoryName, cancellationToken);
    public ValueTask UpdatePauseForAllAsync(bool isPaused, CancellationToken cancellationToken) =>
        _projectEditor.UpdatePauseForAllAsync(isPaused, cancellationToken);
}
