using AgentCommunication.Domain.Messages;

namespace AgentCommunication.Host.Features.Delivery.Unanswered;

internal sealed class UnansweredTaskWatcher : IUnansweredTaskWatcher
{
    private readonly IUnansweredTaskReader _reader;
    private readonly INoticeSchedule _schedule;
    private readonly INoticeSender _sender;

    public UnansweredTaskWatcher(IUnansweredTaskReader reader, INoticeSchedule schedule, INoticeSender sender)
    {
        _reader = reader;
        _schedule = schedule;
        _sender = sender;
    }

    public async ValueTask CheckTasksAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<GroupMessage> tasks = await _reader.GetTasksAsync(cancellationToken);
        _schedule.UpdateTasks(tasks);

        IReadOnlyList<GroupMessage> dueTasks = [.. tasks.Where(_schedule.IsDue)];
        foreach (GroupMessage task in dueTasks)
        {
            bool isAttempted = await _sender.TrySendAsync(task, cancellationToken);
            if (isAttempted)
            {
                _schedule.SetAttempted(task);
            }
        }
    }
}
