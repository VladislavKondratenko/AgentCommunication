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
    private readonly IReachableChats _reachableChats;

    public ChatInbox(
        IStateStore<DeliveryState> store,
        IDeliveryPlanner planner,
        ILetterCleaner cleaner,
        IReachableChats reachableChats)
    {
        _store = store;
        _planner = planner;
        _cleaner = cleaner;
        _reachableChats = reachableChats;
    }

    public ValueTask RegisterChatAsync(AgentChat chat, CancellationToken cancellationToken)
    {
        return _store.UpdateAsync(state => _planner.RegisterChat(state, chat), cancellationToken);
    }

    public async ValueTask AddBatchAsync(LetterBatch batch, CancellationToken cancellationToken)
    {
        await _store.UpdateAsync(state => _planner.PlaceBatch(state, batch), cancellationToken);
        _reachableChats.PublishChange();
    }

    public async ValueTask RemoveMessageAsync(GroupEvent deletion, CancellationToken cancellationToken)
    {
        await _store.UpdateAsync(state => _cleaner.RemoveMessage(state, deletion), cancellationToken);
        // Чат, чию задачу видалили, може взяти наступну з черги.
        _reachableChats.PublishChange();
    }

    public async ValueTask RemoveObsoleteAsync(IReadOnlyCollection<long> groupIds, CancellationToken cancellationToken)
    {
        await _store.UpdateAsync(state => _cleaner.RemoveObsolete(state, groupIds), cancellationToken);
        _reachableChats.RemoveOtherGroups(groupIds);
    }

    public ValueTask AssignTasksAsync(CancellationToken cancellationToken)
    {
        return _store.UpdateAsync(_planner.AssignTasks, cancellationToken);
    }

    public IReadOnlyList<Letter> GetUnreadLetters()
    {
        return _store.GetState().Letters;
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

        if (letters.Count > 0)
        {
            // Чат звільнився: у черзі може бути задача для нього.
            _reachableChats.PublishChange();
        }

        return [.. letters.Select(x => x.Content)];
    }

    // Чат уже не слухає, тож забране повертається: інакше лист зник би непрочитаним.
    private async ValueTask RestoreLettersAsync(IReadOnlyList<Letter> letters)
    {
        await _store.UpdateAsync(
            state => letters.Count == 0 ? state : state with { Letters = [.. state.Letters, .. letters] },
            CancellationToken.None);
        _reachableChats.PublishChange();
    }
}
