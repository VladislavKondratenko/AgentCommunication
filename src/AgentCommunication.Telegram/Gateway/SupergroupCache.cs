using System.Collections.Concurrent;
using TL;

namespace AgentCommunication.Telegram.Gateway;

/// <summary>Ключі доступу до супергруп: без них Telegram не приймає запитів. Живе довше за одне з'єднання.</summary>
internal sealed class SupergroupCache
{
    private readonly ConcurrentDictionary<long, Channel> _supergroups = new();

    public bool IsEmpty => _supergroups.IsEmpty;

    public IReadOnlyList<long> GetIds() => [.. _supergroups.Keys.Order()];
    public Channel? FindSupergroup(long groupId) => _supergroups.GetValueOrDefault(groupId);

    public void AddAll(IEnumerable<Channel> supergroups)
    {
        foreach (Channel supergroup in supergroups)
        {
            long groupId = GroupIdFormat.FormatSupergroupId(supergroup.id);
            _supergroups[groupId] = supergroup;
        }
    }

    // Ключі доступу дійсні лише для акаунта, що їх отримав.
    public void Clear()
    {
        _supergroups.Clear();
    }
}
