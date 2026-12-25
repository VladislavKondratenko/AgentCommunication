using AgentCommunication.Domain.Projects;
using AgentCommunication.Host.Features.Claims;
using AgentCommunication.Host.Features.Delivery.Inbox;
using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Host.Features.Delivery.Agents;

internal sealed class ChatActivity : IChatActivity
{
    // Під час роботи чат звертається лише з новим запитом або зміною файлу, тож кілька хвилин тиші — ще не кінець роботи.
    private static readonly TimeSpan RecentPeriod = TimeSpan.FromMinutes(15);

    private readonly Lock _lock = new();

    // Лише в пам'яті: після перезапуску процесу «нещодавно» починається заново, а писати на диск із кожним хуком задорого.
    private readonly Dictionary<AgentChat, DateTimeOffset> _lastSeen = [];

    private readonly IReachableChats _reachableChats;
    private readonly TimeProvider _timeProvider;

    public ChatActivity(IReachableChats reachableChats, TimeProvider timeProvider)
    {
        _reachableChats = reachableChats;
        _timeProvider = timeProvider;
    }

    public void AddSighting(AgentChat chat, SessionLink? link)
    {
        _reachableChats.UpdateLink(chat, link);
        DateTimeOffset now = _timeProvider.GetUtcNow();
        lock (_lock)
        {
            RemoveOutdated(now);
            _lastSeen[chat] = now;
        }
    }

    public ProjectSummary FillChats(ProjectSummary project)
    {
        DateTimeOffset now = _timeProvider.GetUtcNow();
        IReadOnlyList<DateTimeOffset> recent = GetRecentTimes(project.GroupId, now);
        TimeSpan sinceLast = recent.Count == 0 ? TimeSpan.Zero : now - recent.Max();
        return project with
        {
            ReachableChatCount = _reachableChats.CountChats(project.GroupId),
            RecentChatCount = recent.Count,
            MinutesSinceRecentChat = (int)sinceLast.TotalMinutes,
        };
    }

    private IReadOnlyList<DateTimeOffset> GetRecentTimes(long groupId, DateTimeOffset now)
    {
        lock (_lock)
        {
            RemoveOutdated(now);
            return
            [
                .. _lastSeen
                    .Where(x => x.Key.GroupId == groupId && _reachableChats.IsReachable(x.Key) is false)
                    .Select(x => x.Value),
            ];
        }
    }

    private void RemoveOutdated(DateTimeOffset now)
    {
        IReadOnlyList<AgentChat> outdated = [.. _lastSeen.Where(x => now - x.Value >= RecentPeriod).Select(x => x.Key)];
        foreach (AgentChat chat in outdated)
        {
            _lastSeen.Remove(chat);
        }
    }
}
