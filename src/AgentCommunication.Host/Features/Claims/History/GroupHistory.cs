using System.Collections.Concurrent;
using System.Collections.Immutable;
using AgentCommunication.Domain.Connection;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Resources;
using AgentCommunication.Telegram;

namespace AgentCommunication.Host.Features.Claims.History;

internal sealed class GroupHistory : IGroupHistory
{
    private readonly IGroupMessenger _messenger;
    private readonly ITelegramConnection _connection;
    private readonly TimeProvider _timeProvider;
    private readonly ConcurrentDictionary<long, GroupSnapshot> _snapshots = new();
    // Подія, що прийшла під час читання, чекає на нього: інакше прочитане стерло б її.
    private readonly GroupQueue _queue = new();

    private long _version;

    public GroupHistory(IGroupMessenger messenger, ITelegramConnection connection, TimeProvider timeProvider)
    {
        _messenger = messenger;
        _connection = connection;
        _timeProvider = timeProvider;
    }

    public IReadOnlyList<GroupMessage> GetLoadedMessages(long groupId)
    {
        ConnectionState state = _connection.Status.State;
        if (state is not ConnectionState.Connected)
        {
            throw NotConnectedErrors.BuildException(state);
        }

        return FindLoadedMessages(groupId)
            ?? throw new DomainException(ErrorCode.NotConnected, Texts.Claims_HistoryNotRead);
    }

    public async ValueTask<IReadOnlyList<GroupMessage>> GetMessagesAsync(long groupId, CancellationToken cancellationToken)
    {
        bool isConnected = _connection.Status.State is ConnectionState.Connected;
        IReadOnlyList<GroupMessage>? loaded = isConnected ? FindLoadedMessages(groupId) : null;
        return loaded ?? await FetchMessagesAsync(groupId, cancellationToken);
    }

    public ValueTask<IReadOnlyList<GroupMessage>> FetchMessagesAsync(long groupId, CancellationToken cancellationToken)
    {
        return _queue.RunAsync(groupId, () => FetchCoreAsync(groupId, cancellationToken), cancellationToken);
    }

    public ValueTask AddAsync(GroupMessage message, CancellationToken cancellationToken)
    {
        return _queue.RunAsync(message.GroupId, () => SetMessageAsync(message), cancellationToken);
    }

    public async ValueTask ApplyAsync(GroupEvent groupEvent, CancellationToken cancellationToken)
    {
        if (groupEvent.Kind is GroupEventKind.Deleted)
        {
            await _queue.RunAsync(groupEvent.GroupId, () => RemoveMessageAsync(groupEvent), cancellationToken);
        }
        else if (groupEvent.Message is GroupMessage message)
        {
            await AddAsync(message, cancellationToken);
        }
    }

    public void Reset()
    {
        Interlocked.Increment(ref _version);
    }

    public void RemoveOtherGroups(IReadOnlyCollection<long> groupIds)
    {
        foreach (long groupId in _snapshots.Keys.Except(groupIds))
        {
            _snapshots.TryRemove(groupId, out _);
        }
    }

    private IReadOnlyList<GroupMessage>? FindLoadedMessages(long groupId)
    {
        GroupSnapshot snapshot = GetSnapshot(groupId);
        if (snapshot.LoadedVersion != Interlocked.Read(ref _version))
        {
            return null;
        }

        DateTimeOffset since = ComputeWindowStart();
        return [.. snapshot.Messages.Values.Where(x => x.SentAt >= since)];
    }

    private async ValueTask<IReadOnlyList<GroupMessage>> FetchCoreAsync(
        long groupId, CancellationToken cancellationToken)
    {
        HistoryQuery query = new()
        {
            GroupId = groupId,
            Since = ComputeWindowStart(),
        };
        // Номер береться до читання: розрив посеред нього робить прочитане неповним.
        long version = Interlocked.Read(ref _version);
        IReadOnlyList<GroupMessage> history = await _messenger.ReadHistoryAsync(query, cancellationToken);

        GroupSnapshot snapshot = new()
        {
            LoadedVersion = version,
            Messages = history.ToImmutableSortedDictionary(x => x.Id, x => x),
        };
        _snapshots[groupId] = snapshot;
        return [.. snapshot.Messages.Values];
    }

    private ValueTask SetMessageAsync(GroupMessage message)
    {
        GroupSnapshot snapshot = GetSnapshot(message.GroupId);
        GroupMessage? known = snapshot.Messages.GetValueOrDefault(message.Id);
        if (known is null || MessageVersion.IsOutdated(message, known) is false)
        {
            _snapshots[message.GroupId] = snapshot with { Messages = snapshot.Messages.SetItem(message.Id, message) };
        }

        return ValueTask.CompletedTask;
    }

    private ValueTask RemoveMessageAsync(GroupEvent groupEvent)
    {
        GroupSnapshot snapshot = GetSnapshot(groupEvent.GroupId);
        ImmutableSortedDictionary<long, GroupMessage> remaining = snapshot.Messages.Remove(groupEvent.MessageId);
        _snapshots[groupEvent.GroupId] = snapshot with { Messages = remaining };
        return ValueTask.CompletedTask;
    }

    private GroupSnapshot GetSnapshot(long groupId)
    {
        return _snapshots.GetValueOrDefault(groupId) ?? new();
    }

    private DateTimeOffset ComputeWindowStart()
    {
        return _timeProvider.GetUtcNow() - HistoryWindow.Length;
    }
}
