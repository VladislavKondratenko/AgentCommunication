using AgentCommunication.Host.Features.Claims;
using AgentCommunication.Host.Features.Claims.Storage;
using AgentCommunication.Protocol.Agents;
using AgentCommunication.Telegram;

namespace AgentCommunication.Host.Features.Delivery.Inbox;

internal sealed class ChatInbox : IChatInbox
{
    private readonly IStateStore<DeliveryState> _store;
    private readonly IDeliveryPlanner _planner;
    private readonly ILetterCleaner _cleaner;
    private readonly IWaitingRoom _waitingRoom;

    public ChatInbox(
        IStateStore<DeliveryState> store, IDeliveryPlanner planner, ILetterCleaner cleaner, IWaitingRoom waitingRoom)
    {
        _store = store;
        _planner = planner;
        _cleaner = cleaner;
        _waitingRoom = waitingRoom;
    }

    public ValueTask RegisterChatAsync(AgentChat chat, CancellationToken cancellationToken)
    {
        return _store.UpdateAsync(state => _planner.RegisterChat(state, chat), cancellationToken);
    }

    public async ValueTask AddBatchAsync(LetterBatch batch, CancellationToken cancellationToken)
    {
        await _store.UpdateAsync(state => _planner.PlaceBatch(state, batch), cancellationToken);
        _waitingRoom.PublishArrival();
    }

    public ValueTask RemoveMessageAsync(GroupEvent deletion, CancellationToken cancellationToken)
    {
        return _store.UpdateAsync(state => _cleaner.RemoveMessage(state, deletion), cancellationToken);
    }

    public async ValueTask RemoveObsoleteAsync(IReadOnlyCollection<long> groupIds, CancellationToken cancellationToken)
    {
        await _store.UpdateAsync(state => _cleaner.RemoveObsolete(state, groupIds), cancellationToken);
        _waitingRoom.RemoveOtherGroups(groupIds);
    }

    public async ValueTask<IReadOnlyList<InboxMessage>> ReadAsync(AgentChat chat, CancellationToken cancellationToken)
    {
        IReadOnlyList<Letter> letters = [];
        await _store.UpdateAsync(
            state =>
            {
                DeliveryState seen = _planner.RegisterChat(state, chat);
                letters = _planner.FindLetters(seen, chat);
                return letters.Count == 0 ? seen : seen with { Letters = [.. seen.Letters.Except(letters)] };
            },
            cancellationToken);

        if (cancellationToken.IsCancellationRequested)
        {
            await RestoreLettersAsync(letters);
            cancellationToken.ThrowIfCancellationRequested();
        }

        return [.. letters.Select(x => x.Content)];
    }

    public async ValueTask<IReadOnlyList<InboxMessage>> WaitAsync(AgentChat chat, CancellationToken cancellationToken)
    {
        WaitingSeat seat = new() { Chat = chat };
        _waitingRoom.Add(seat);
        try
        {
            return await WaitCoreAsync(seat, cancellationToken);
        }
        finally
        {
            _waitingRoom.Remove(seat);
        }
    }

    private async ValueTask<IReadOnlyList<InboxMessage>> WaitCoreAsync(
        WaitingSeat seat, CancellationToken cancellationToken)
    {
        while (true)
        {
            Task arrival = _waitingRoom.GetNextArrival();
            IReadOnlyList<InboxMessage> messages = await ReadAsync(seat.Chat, cancellationToken);
            if (messages.Count > 0 || _waitingRoom.HasSeat(seat) is false)
            {
                return messages;
            }

            await arrival.WaitAsync(cancellationToken);
        }
    }

    // Чат уже не слухає, тож забране повертається: інакше лист зник би непрочитаним.
    private async ValueTask RestoreLettersAsync(IReadOnlyList<Letter> letters)
    {
        await _store.UpdateAsync(
            state => letters.Count == 0 ? state : state with { Letters = [.. state.Letters, .. letters] },
            CancellationToken.None);
        _waitingRoom.PublishArrival();
    }
}
