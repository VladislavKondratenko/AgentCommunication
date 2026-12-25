using AgentCommunication.Host.Features.Projects.Storage;
using AgentCommunication.Telegram;

namespace AgentCommunication.Host.Features.Projects.Services;

internal sealed class GroupWhitelist : IGroupWhitelist
{
    private readonly IProjectStore _store;

    public GroupWhitelist(IProjectStore store)
    {
        _store = store;
    }

    public bool IsAllowed(long groupId)
    {
        return _store.GetProjects().FindByGroup(groupId) is not null;
    }
}
