using AgentCommunication.Host.Features.Claims;
using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Host.Features.Delivery.Inbox;

internal sealed class ReachableChats : IReachableChats
{
    // Одна невдача — ще не закритий чат: ноутбук міг щойно прокинутися, а процес — забаритися з відповіддю.
    private const int MaximumFailureCount = 2;

    private readonly Lock _lock = new();
    private readonly Dictionary<AgentChat, ReachableChat> _chats = [];

    // Адреси й прибраних чатів: лише так видно, що після /clear новий чат замінив саме цей. Токенів тут немає (A10).
    private readonly Dictionary<AgentChat, string> _lastAddresses = [];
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

    public void AddFailure(ReachableChat chat)
    {
        lock (_lock)
        {
            ReachableChat? known = _chats.GetValueOrDefault(chat.Chat);
            if (known is null || known.Link != chat.Link || known.FailureCount != chat.FailureCount)
            {
                return;
            }

            int failureCount = known.FailureCount + 1;
            if (failureCount < MaximumFailureCount)
            {
                _chats[chat.Chat] = known with { FailureCount = failureCount };
                return;
            }

            _chats.Remove(chat.Chat);
        }

        PublishChange();
    }

    public void ResetFailures(ReachableChat chat)
    {
        lock (_lock)
        {
            ReachableChat? known = _chats.GetValueOrDefault(chat.Chat);
            if (known is not null && known.Link == chat.Link)
            {
                _chats[chat.Chat] = known with { FailureCount = 0 };
            }
        }
    }

    public void RemoveOtherGroups(IReadOnlyCollection<long> groupIds)
    {
        lock (_lock)
        {
            // Адресу записано для кожного чату з каналом, тож перелік повний.
            IReadOnlyList<AgentChat> removed =
                [.. _lastAddresses.Keys.Where(x => groupIds.Contains(x.GroupId) is false)];
            foreach (AgentChat chat in removed)
            {
                _chats.Remove(chat);
                _lastAddresses.Remove(chat);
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

    public bool IsSuccessor(AgentChat previous, AgentChat chat)
    {
        lock (_lock)
        {
            string? address = _lastAddresses.GetValueOrDefault(previous);
            return address is not null && _chats.GetValueOrDefault(chat)?.Link.Address == address;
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

    // Та сама сесія в іншій групі лишається: чат перейшов до теки іншого проєкту, але живий.
    private void RemoveReplaced(AgentChat chat, SessionLink link)
    {
        IReadOnlyList<AgentChat> replaced =
        [
            .. _chats.Values
                .Where(x => x.Link.Address == link.Address && x.Chat.SessionId != chat.SessionId)
                .Select(x => x.Chat),
        ];
        foreach (AgentChat other in replaced)
        {
            _chats.Remove(other);
        }
    }

    private void SetLink(AgentChat chat, SessionLink? link)
    {
        if (link is null)
        {
            _chats.Remove(chat);
        }
        else
        {
            RemoveReplaced(chat, link);
            ReachableChat? known = _chats.GetValueOrDefault(chat);
            // Звернення доводить, що чат живий, але не що його канал відповідає.
            int failureCount = known?.Link == link ? known.FailureCount : 0;
            _chats[chat] = new()
            {
                Chat = chat,
                Link = link,
                LastSeenAt = _timeProvider.GetUtcNow(),
                FailureCount = failureCount,
            };
            _lastAddresses[chat] = link.Address;
        }
    }
}
