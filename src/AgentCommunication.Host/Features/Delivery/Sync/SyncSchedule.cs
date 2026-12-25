using AgentCommunication.Domain.Connection;
using AgentCommunication.Host.Features.Claims.History;
using AgentCommunication.Telegram;

namespace AgentCommunication.Host.Features.Delivery.Sync;

internal sealed class SyncSchedule : ISyncSchedule
{
    private readonly ITelegramConnection _connection;
    private readonly IGroupHistory _history;
    private readonly TimeProvider _timeProvider;
    private readonly Lock _lock = new();
    private readonly HashSet<long> _syncedGroups = [];
    private readonly Dictionary<long, GroupRetry> _retries = [];

    private long _version;
    private long? _userId;

    public SyncSchedule(ITelegramConnection connection, IGroupHistory history, TimeProvider timeProvider)
    {
        _connection = connection;
        _history = history;
        _timeProvider = timeProvider;
    }

    public long Version
    {
        get
        {
            lock (_lock)
            {
                return _version;
            }
        }
    }

    public void CheckConnection()
    {
        lock (_lock)
        {
            ConnectionStatus status = _connection.Status;
            long? userId = status.State is ConnectionState.Connected ? status.UserId : null;
            if (userId is null || userId != _userId)
            {
                _retries.Clear();
                ResetGroups();
            }

            _userId = userId;
        }
    }

    public bool IsSynced(long groupId)
    {
        lock (_lock)
        {
            return _syncedGroups.Contains(groupId);
        }
    }

    public bool IsDue(long groupId)
    {
        lock (_lock)
        {
            GroupRetry? retry = _retries.GetValueOrDefault(groupId);
            bool isPaused = retry is not null && _timeProvider.GetUtcNow() < retry.RetryAt;
            return _userId is not null && isPaused is false && _syncedGroups.Contains(groupId) is false;
        }
    }

    public bool IsFailing(long groupId)
    {
        lock (_lock)
        {
            return _retries.ContainsKey(groupId);
        }
    }

    public void SetSynced(long groupId, long version)
    {
        lock (_lock)
        {
            _retries.Remove(groupId);
            if (version == _version)
            {
                _syncedGroups.Add(groupId);
            }
        }
    }

    public void SetFailed(long groupId)
    {
        lock (_lock)
        {
            TimeSpan? previousPause = _retries.GetValueOrDefault(groupId)?.Pause;
            TimeSpan pause = RetryPause.ComputeNext(previousPause);
            _syncedGroups.Remove(groupId);
            _retries[groupId] = new() { Pause = pause, RetryAt = _timeProvider.GetUtcNow() + pause };
        }
    }

    public void RemoveOtherGroups(IReadOnlyCollection<long> groupIds)
    {
        lock (_lock)
        {
            _syncedGroups.IntersectWith(groupIds);
            foreach (long groupId in _retries.Keys.Except(groupIds).ToList())
            {
                _retries.Remove(groupId);
            }
        }
    }

    public void Reset()
    {
        lock (_lock)
        {
            ResetGroups();
        }
    }

    private void ResetGroups()
    {
        _version++;
        _syncedGroups.Clear();
        _history.Reset();
    }
}
