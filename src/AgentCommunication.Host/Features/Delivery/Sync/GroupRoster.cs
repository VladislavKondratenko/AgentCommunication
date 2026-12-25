using AgentCommunication.Domain.Projects;
using AgentCommunication.Host.Features.Claims.History;
using AgentCommunication.Host.Features.Claims.Sending;
using AgentCommunication.Host.Features.Delivery.Inbox;
using AgentCommunication.Host.Features.Projects.Services;

namespace AgentCommunication.Host.Features.Delivery.Sync;

internal sealed class GroupRoster : IGroupRoster
{
    private readonly IProjectRegistry _projects;
    private readonly IChatInbox _inbox;
    private readonly ISentMessageLog _sentMessages;
    private readonly IGroupHistory _history;
    private readonly ISyncSchedule _schedule;

    public GroupRoster(
        IProjectRegistry projects,
        IChatInbox inbox,
        ISentMessageLog sentMessages,
        IGroupHistory history,
        ISyncSchedule schedule)
    {
        _projects = projects;
        _inbox = inbox;
        _sentMessages = sentMessages;
        _history = history;
        _schedule = schedule;
    }

    public async ValueTask UpdateAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<long> groupIds = await GetGroupIdsAsync(cancellationToken);

        _sentMessages.CheckState();
        await _inbox.RemoveObsoleteAsync(groupIds, cancellationToken);
        _history.RemoveOtherGroups(groupIds);
        _schedule.RemoveOtherGroups(groupIds);
        _schedule.CheckConnection();
    }

    public async ValueTask<IReadOnlyList<long>> FindBehindGroupsAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<long> groupIds = await GetGroupIdsAsync(cancellationToken);
        return [.. groupIds.Where(_schedule.IsDue)];
    }

    private async ValueTask<IReadOnlyList<long>> GetGroupIdsAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<ProjectSummary> projects = await _projects.GetAllAsync(cancellationToken);
        return [.. projects.Select(x => x.GroupId).Distinct()];
    }
}
