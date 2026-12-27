using AgentCommunication.Domain.Connection;
using AgentCommunication.Domain.Messages;
using AgentCommunication.Domain.Projects;
using AgentCommunication.Host.Features.Claims.History;
using AgentCommunication.Host.Features.Projects.Services;
using AgentCommunication.Telegram;

namespace AgentCommunication.Host.Features.Delivery.Unanswered;

internal sealed class UnansweredTaskReader : IUnansweredTaskReader
{
    private readonly ITelegramConnection _connection;
    private readonly IProjectRegistry _projects;
    private readonly IGroupHistory _history;
    private readonly ITaskMessageParser _taskParser;
    private readonly ITaskAnswerFinder _answerFinder;

    public UnansweredTaskReader(
        ITelegramConnection connection,
        IProjectRegistry projects,
        IGroupHistory history,
        ITaskMessageParser taskParser,
        ITaskAnswerFinder answerFinder)
    {
        _connection = connection;
        _projects = projects;
        _history = history;
        _taskParser = taskParser;
        _answerFinder = answerFinder;
    }

    public async ValueTask<IReadOnlyList<GroupMessage>> GetTasksAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<ProjectSummary> projects = await _projects.GetAllAsync(cancellationToken);
        return
        [
            .. projects
                .Select(x => x.GroupId)
                .Distinct()
                .SelectMany(FindTasks)
                .OrderBy(x => x.GroupId)
                .ThenBy(x => x.Id),
        ];
    }

    public bool IsUnanswered(GroupMessage task)
    {
        return FindTasks(task.GroupId).Any(x => x.Id == task.Id);
    }

    private IReadOnlyList<GroupMessage> FindTasks(long groupId)
    {
        ConnectionStatus status = _connection.Status;
        if (status.State is not ConnectionState.Connected || status.UserId is not long ownerId)
        {
            return [];
        }

        IReadOnlyList<GroupMessage> history = _history.FindLoadedMessages(groupId) ?? [];
        return
        [
            .. history
                .Where(x => x.AuthorId == ownerId && _taskParser.Parse(x) is not null)
                .Where(x => _answerFinder.HasAnswer(x, history) is false),
        ];
    }
}
