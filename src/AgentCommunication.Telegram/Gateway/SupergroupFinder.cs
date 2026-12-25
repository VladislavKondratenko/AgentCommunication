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
        List<ChatBase> groups = [.. loaded.chats.Values.Where(IsActiveGroup)];
        _cache.AddAll(groups.OfType<Channel>());

        IEnumerable<GroupSummary> summaries = groups.Select(BuildSummary);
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

    private static bool IsActiveGroup(ChatBase chat)
    {
        return chat switch
        {
            Channel channel => channel.IsActive && channel.flags.HasFlag(Channel.Flags.megagroup),
            Chat basicGroup => basicGroup.IsActive,
            _ => false,
        };
    }

    private static GroupSummary BuildSummary(ChatBase chat)
    {
        bool isSupergroup = chat is Channel;
        return new()
        {
            Id = isSupergroup ? GroupIdFormat.FormatSupergroupId(chat.ID) : GroupIdFormat.FormatBasicGroupId(chat.ID),
            Title = chat.Title,
            MemberCount = chat switch
            {
                Channel channel => channel.participants_count,
                Chat basicGroup => basicGroup.participants_count,
                _ => 0,
            },
            IsSupergroup = isSupergroup,
        };
    }
}
