using AgentCommunication.Host.Features.Claims;
using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Host.Features.Delivery.Inbox;

internal sealed class ReachableChats : IReachableChats
{
    private readonly Lock _lock = new();
    private readonly Dictionary<AgentChat, ReachableChat> _chats = [];
    private readonly TimeProvider _timeProvider;

    private TaskCompletionSource _change = BuildChange();

    public ReachableChats(TimeProvider timeProvider)
    {
        _timeProvider = timeProvider;
    }

    public void UpdateLink(AgentChat chat, SessionLink? link)
    {
        bool isChanged;
        lock (_lock)
        {
            SessionLink? known = _chats.GetValueOrDefault(chat)?.Link;
            isChanged = known != link;
            SetLink(chat, link);
        }

        if (isChanged)
        {
            PublishChange();
        }
    }

    public void RemoveLink(ReachableChat chat)
    {
        lock (_lock)
        {
            SessionLink? known = _chats.GetValueOrDefault(chat.Chat)?.Link;
            if (known != chat.Link)
            {
                return;
            }

            _chats.Remove(chat.Chat);
        }

        PublishChange();
    }

    public void RemoveOtherGroups(IReadOnlyCollection<long> groupIds)
    {
        lock (_lock)
        {
            IReadOnlyList<AgentChat> removed = [.. _chats.Keys.Where(x => groupIds.Contains(x.GroupId) is false)];
            foreach (AgentChat chat in removed)
            {
                _chats.Remove(chat);
            }
        }
    }

    public bool IsReachable(AgentChat chat)
    {
        lock (_lock)
        {
            return _chats.ContainsKey(chat);
        }
    }

    public int CountChats(long groupId)
    {
        lock (_lock)
        {
            return _chats.Keys.Count(x => x.GroupId == groupId);
        }
    }

    public IReadOnlyList<ReachableChat> GetAll()
    {
        lock (_lock)
        {
            return
            [
                .. _chats.Values
                    .OrderBy(x => x.Chat.GroupId)
                    .ThenBy(x => x.Chat.SessionId, StringComparer.Ordinal),
            ];
        }
    }

    public IReadOnlyList<ReachableChat> FindInGroup(long groupId)
    {
        lock (_lock)
        {
            return
            [
                .. _chats.Values
                    .Where(x => x.Chat.GroupId == groupId)
                    .OrderByDescending(x => x.LastSeenAt)
                    .ThenBy(x => x.Chat.SessionId, StringComparer.Ordinal),
            ];
        }
    }

    public Task GetNextChange()
    {
        lock (_lock)
        {
            return _change.Task;
        }
    }

    public void PublishChange()
    {
        lock (_lock)
        {
            _change.SetResult();
            _change = BuildChange();
        }
    }

    private static TaskCompletionSource BuildChange()
    {
        // Інакше той, хто чекає на зміну, виконувався б усередині блокування.
        return new(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    private void SetLink(AgentChat chat, SessionLink? link)
    {
        if (link is null)
        {
            _chats.Remove(chat);
        }
        else
        {
            _chats[chat] = new() { Chat = chat, Link = link, LastSeenAt = _timeProvider.GetUtcNow() };
        }
    }
}
