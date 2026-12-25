using AgentCommunication.Domain.Connection;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Host.Resources;
using AgentCommunication.Telegram;

namespace AgentCommunication.Host.Features.Projects.Services;

internal sealed class SupergroupReader : ISupergroupReader
{
    private readonly IGroupDirectory _groupDirectory;

    public SupergroupReader(IGroupDirectory groupDirectory)
    {
        _groupDirectory = groupDirectory;
    }

    public async ValueTask<GroupSummary> GetSupergroupAsync(long groupId, CancellationToken cancellationToken)
    {
        IReadOnlyList<GroupSummary> groups = await _groupDirectory.GetGroupsAsync(cancellationToken);
        // Звичайна група й супергрупа нумеруються в Telegram окремо, тож id можуть збігтися.
        GroupSummary group = groups.Where(x => x.Id == groupId).OrderByDescending(x => x.IsSupergroup).FirstOrDefault()
            ?? throw new DomainException(ErrorCode.InvalidInput, Texts.GroupNotFound);

        return group.IsSupergroup
            ? group
            : throw new DomainException(ErrorCode.GroupNotSupergroup, Texts.GroupNotSupergroup);
    }
}
