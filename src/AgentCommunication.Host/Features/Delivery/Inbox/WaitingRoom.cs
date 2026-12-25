using AgentCommunication.Host.Features.Claims;

namespace AgentCommunication.Host.Features.Delivery.Inbox;

internal sealed class WaitingRoom : IWaitingRoom
{
    private readonly Lock _lock = new();
    private readonly HashSet<WaitingSeat> _seats = [];

    private TaskCompletionSource _arrival = BuildArrival();

    public void Add(WaitingSeat seat)
    {
        lock (_lock)
        {
            _seats.Add(seat);
        }
    }

    public void Remove(WaitingSeat seat)
    {
        lock (_lock)
        {
            _seats.Remove(seat);
        }

        PublishArrival();
    }

    public void RemoveOtherGroups(IReadOnlyCollection<long> groupIds)
    {
        int removedCount;
        lock (_lock)
        {
            removedCount = _seats.RemoveWhere(x => groupIds.Contains(x.Chat.GroupId) is false);
        }

        if (removedCount > 0)
        {
            PublishArrival();
        }
    }

    public bool HasSeat(WaitingSeat seat)
    {
        lock (_lock)
        {
            return _seats.Contains(seat);
        }
    }

    public bool IsWaiting(AgentChat chat)
    {
        lock (_lock)
        {
            return _seats.Any(x => x.Chat == chat);
        }
    }

    public int CountChats(long groupId)
    {
        lock (_lock)
        {
            return _seats.Select(x => x.Chat).Where(x => x.GroupId == groupId).Distinct().Count();
        }
    }

    public Task GetNextArrival()
    {
        lock (_lock)
        {
            return _arrival.Task;
        }
    }

    public void PublishArrival()
    {
        lock (_lock)
        {
            _arrival.SetResult();
            _arrival = BuildArrival();
        }
    }

    private static TaskCompletionSource BuildArrival()
    {
        // Інакше чати, що прокинулися, виконувалися б усередині блокування.
        return new(TaskCreationOptions.RunContinuationsAsynchronously);
    }
}
