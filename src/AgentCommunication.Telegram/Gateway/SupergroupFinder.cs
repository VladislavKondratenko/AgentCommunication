using AgentCommunication.Domain.Connection;
using AgentCommunication.Telegram.Notices;
using TL;
using WTelegram;

namespace AgentCommunication.Telegram.Gateway;

/// <summary>Групи акаунта одного з'єднання.</summary>
internal sealed class SupergroupFinder
{
    private readonly Client _client;
    private readonly LibraryCallRunner _calls;
    private readonly SupergroupCache _cache;

    public SupergroupFinder(Client client, LibraryCallRunner calls, SupergroupCache cache)
    {
        _client = client;
        _calls = calls;
        _cache = cache;
    }

    public async ValueTask<IReadOnlyList<GroupSummary>> LoadGroupsAsync(CancellationToken cancellationToken)
    {
        Messages_Chats loaded = await _calls.RunAsync(_client.Messages_GetAllChats, cancellationToken);
        List<ChatBase> groups = [.. loaded.chats.Values.Where(GroupSummaryBuilder.IsActiveGroup)];
        _cache.AddAll(groups.OfType<Channel>());

        IEnumerable<GroupSummary> summaries = groups.Select(GroupSummaryBuilder.BuildSummary);
        return [.. summaries.OrderBy(group => group.Title, StringComparer.OrdinalIgnoreCase).ThenBy(group => group.Id)];
    }

    public async ValueTask<IReadOnlyList<long>> GetIdsAsync(CancellationToken cancellationToken)
    {
        if (_cache.IsEmpty)
        {
            await LoadGroupsAsync(cancellationToken);
        }

        return _cache.GetIds();
    }

    public async ValueTask<Channel> FindAsync(long groupId, CancellationToken cancellationToken)
    {
        if (GroupIdFormat.IsSupergroupId(groupId) is false)
        {
            throw new GatewayException(GatewayFailure.NotSupergroup, NoticeCode.NotSupergroup);
        }

        if (_cache.FindSupergroup(groupId) is null)
        {
            await LoadGroupsAsync(cancellationToken);
        }

        return _cache.FindSupergroup(groupId)
            ?? throw new GatewayException(GatewayFailure.Rejected, NoticeCode.GroupUnavailable);
    }
}
