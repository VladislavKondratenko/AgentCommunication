using System.Collections.Concurrent;
using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Claims;
using AgentCommunication.Host.Features.Claims.Dialog;
using AgentCommunication.Host.Features.Claims.Storage;
using AgentCommunication.Protocol.Agents;
using AgentCommunication.Telegram;

namespace AgentCommunication.Host.Features.Delivery.Inbox;

internal sealed class ChatInbox : IChatInbox
{
    private readonly ConcurrentDictionary<AgentChat, int> _readingCounts = [];
    private readonly IStateStore<DeliveryState> _store;
    private readonly IDeliveryPlanner _planner;
    private readonly ILetterCleaner _cleaner;
    private readonly IReachableChats _reachableChats;
    private readonly IOrchestratorAppointer _appointer;
    private readonly IDialogLimiter _dialogLimiter;
    private readonly IAlbumFinder _albumFinder;

    public ChatInbox(
        IStateStore<DeliveryState> store,
        IDeliveryPlanner planner,
        ILetterCleaner cleaner,
        IReachableChats reachableChats,
        IOrchestratorAppointer appointer,
        IDialogLimiter dialogLimiter,
        IAlbumFinder albumFinder)
    {
        _store = store;
        _planner = planner;
        _cleaner = cleaner;
        _reachableChats = reachableChats;
        _appointer = appointer;
        _dialogLimiter = dialogLimiter;
        _albumFinder = albumFinder;
    }

    public ValueTask RegisterChatAsync(AgentChat chat, CancellationToken cancellationToken)
    {
        return _store.UpdateAsync(state => _planner.RegisterChat(state, chat), cancellationToken);
    }

    public async ValueTask SetOrchestratorAsync(
        OrchestratorAppointment appointment, CancellationToken cancellationToken)
    {
        await _store.UpdateAsync(
            state =>
            {
                DeliveryState seen = _planner.RegisterChat(state, appointment.Chat);
                return _appointer.SetOrchestrator(seen, appointment);
            },
            cancellationToken);
        // Задачі з черги тепер його: сигнал про них має піти одразу.
        _reachableChats.PublishChange();
    }

    public AgentChat? FindOrchestrator(long groupId)
    {
        return _store.GetState().FindOrchestrator(groupId);
    }

    public IReadOnlySet<long> FindNewMessageIds(LetterBatch batch)
    {
        DeliveryState state = _store.GetState();
        DeliveryState placed = _planner.PlaceBatch(state, batch);
        IEnumerable<long> knownIds = FindMessageIds(state, batch.Source.GroupId);
        return FindMessageIds(placed, batch.Source.GroupId).Except(knownIds).ToHashSet();
    }

    public async ValueTask AddBatchAsync(LetterBatch batch, CancellationToken cancellationToken)
    {
        await _store.UpdateAsync(state => _planner.PlaceBatch(state, batch), cancellationToken);
        _reachableChats.PublishChange();
    }

    public async ValueTask AddReactionAsync(Letter reaction, CancellationToken cancellationToken)
    {
        await _store.UpdateAsync(
            state => HasReaction(state, reaction) ? state : state with { Letters = [.. state.Letters, reaction] },
            cancellationToken);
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

    public IReadOnlyList<Letter> GetWakingLetters()
    {
        DeliveryState state = _store.GetState();
        return _planner.FindWakingLetters(state);
    }

    public Letter? FindUnreadTask(long groupId, long messageId)
    {
        // Задача власника завжди варта пробудження, тож серед цих листів вона є, доки її не прочитали.
        return GetWakingLetters()
            .Where(x => x.GroupId == groupId && x.Content.Kind is InboxMessageKind.Task)
            .FirstOrDefault(x => x.Content.Message.Id == messageId);
    }

    public async ValueTask<IReadOnlyList<InboxMessage>> ReadAsync(AgentChat chat, CancellationToken cancellationToken)
    {
        IReadOnlyList<Letter> letters = [];
        IReadOnlyList<InboxMessage> messages = [];
        await _store.UpdateAsync(
            state =>
            {
                DeliveryState seen = _planner.RegisterChat(state, chat);
                letters = FindPortion(seen, chat);
                // До запису: збій тут лишає листи непрочитаними.
                messages = BuildMessages(letters, chat);
                return letters.Count == 0 ? seen : _cleaner.RemoveRead(seen, letters, chat);
            },
            cancellationToken);

        if (cancellationToken.IsCancellationRequested)
        {
            await RestoreLettersAsync(letters);
            cancellationToken.ThrowIfCancellationRequested();
        }

        if (letters.Count > 0)
        {
            CountReading(chat);
            // Чат звільнився: у черзі може бути задача для нього, а у скриньці — решта листів.
            _reachableChats.PublishChange();
        }

        return messages;
    }

    public int CountReadings(AgentChat chat)
    {
        return _readingCounts.GetValueOrDefault(chat);
    }

    private static bool HasReaction(DeliveryState state, Letter reaction)
    {
        return state.Letters
            .Where(x => x.GroupId == reaction.GroupId && x.Content.Kind is InboxMessageKind.OwnerReaction)
            .Any(x => x.Content.Message.Id == reaction.Content.Message.Id);
    }

    private static IEnumerable<long> FindMessageIds(DeliveryState state, long groupId)
    {
        return state.Letters.Where(x => x.GroupId == groupId).Select(x => x.Content.Message.Id);
    }

    private IReadOnlyList<Letter> FindPortion(DeliveryState state, AgentChat chat)
    {
        IReadOnlyList<Letter> unread = _planner.FindLetters(state, chat);
        return LetterPortion.SelectNext(unread);
    }

    private void CountReading(AgentChat chat)
    {
        _readingCounts.AddOrUpdate(chat, addValue: 1, (_, count) => count + 1);
    }

    // Оркестраторові могли дістатися кілька листів про ту саму заявку: по одному від кожного закритого чату. Відповідь
    // власника на повідомлення — інша новина, ніж саме повідомлення (X63).
    private IReadOnlyList<InboxMessage> BuildMessages(IReadOnlyList<Letter> letters, AgentChat chat)
    {
        return
        [
            .. letters
                .Select(x => x.Content)
                .DistinctBy(x => (x.Message.Id, x.Reaction))
                .Select(x => AgentMark.IsMarked(x.Message.Text) ? FillReplyCount(x, chat) : x)
                .Select(_albumFinder.FillAlbumIds),
        ];
    }

    private InboxMessage FillReplyCount(InboxMessage message, AgentChat chat)
    {
        return message with { OwnReplyCount = _dialogLimiter.CountReplies(chat, message.Message.Id) };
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
