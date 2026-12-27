using System.Collections.Concurrent;
using AgentCommunication.Host.Features.Claims.History;
using AgentCommunication.Host.Features.Claims.Storage;

namespace AgentCommunication.Host.Features.Claims.Sending;

internal sealed class SentMessageLog : ISentMessageLog
{
    private readonly IStateStore<SentMessagesState> _store;
    // За id, а не за записом: змінений запис замінює попередній, а не стає поруч із ним.
    private readonly ConcurrentDictionary<(long GroupId, long MessageId), SentMessage> _unsaved = new();

    public SentMessageLog(IStateStore<SentMessagesState> store)
    {
        _store = store;
    }

    public void CheckState()
    {
        _store.GetState();
    }

    public SentMessage? FindMessage(long groupId, long messageId)
    {
        // Незбережене читається першим: щойно записане зникає звідти лише після появи у стані.
        SentMessage? unsaved = FindMessage(_unsaved.Values, groupId, messageId);
        IReadOnlyList<SentMessage> saved = _store.GetState().Messages;
        return unsaved ?? FindMessage(saved, groupId, messageId);
    }

    public IReadOnlyList<SentMessage> FindClaims(long groupId)
    {
        return FindMessages(groupId, SentMessageKind.Claim);
    }

    public IReadOnlySet<long> FindClaimIds(AgentChat chat)
    {
        return FindClaims(chat.GroupId).Where(x => x.Chat == chat).Select(x => x.MessageId).ToHashSet();
    }

    public IReadOnlySet<long> FindReplyIds(AgentChat chat)
    {
        return FindReplies(chat).Where(x => x.IsAgreement is false).Select(x => x.MessageId).ToHashSet();
    }

    public IReadOnlySet<long> FindAgreementIds(AgentChat chat)
    {
        return FindReplies(chat).Where(x => x.IsAgreement).Select(x => x.MessageId).ToHashSet();
    }

    public IReadOnlySet<long> FindAnsweredQuestionIds(long groupId)
    {
        return FindMessages(groupId, SentMessageKind.Reply).Where(x => x.IsAnswered).Select(x => x.MessageId).ToHashSet();
    }

    public IReadOnlyList<SentMessage> FindOpenQuestions()
    {
        return
        [
            .. GetMessages()
                .Where(x => x.IsQuestion && x.IsAnswered is false && x.IsExpired is false)
                .OrderBy(x => x.Chat.GroupId)
                .ThenBy(x => x.MessageId),
        ];
    }

    public async ValueTask AddAsync(SentMessage message, CancellationToken cancellationToken)
    {
        _unsaved[GetKey(message)] = message;
        IReadOnlyList<SentMessage> saved = [];
        // Старіших за вікно історії повідомлень утиліта вже не бачить, тож і зв'язок не потрібен.
        DateTimeOffset oldest = message.SentAt - HistoryWindow.Length;
        await _store.UpdateAsync(
            state =>
            {
                // Саме тут, а не раніше: інакше старий запис, що чекав своєї черги, стер би новіший із тим самим id.
                saved = [.. _unsaved.Values.OrderBy(x => x.MessageId)];
                HashSet<(long GroupId, long MessageId)> savedKeys = [.. saved.Select(GetKey)];
                IEnumerable<SentMessage> kept =
                    state.Messages.Where(x => savedKeys.Contains(GetKey(x)) is false && x.SentAt >= oldest);
                return state with { Messages = [.. kept, .. saved] };
            },
            cancellationToken);

        foreach (SentMessage savedMessage in saved)
        {
            // Лише той самий запис: новіший міг з'явитися під час збереження.
            KeyValuePair<(long GroupId, long MessageId), SentMessage> written = new(GetKey(savedMessage), savedMessage);
            _unsaved.TryRemove(written);
        }
    }

    public ValueTask SetAnsweredAsync(SentMessage question, CancellationToken cancellationToken)
    {
        SentMessage answered = question with { IsAnswered = true };
        return AddAsync(answered, cancellationToken);
    }

    public ValueTask SetExpiredAsync(SentMessage question, CancellationToken cancellationToken)
    {
        SentMessage expired = question with { IsExpired = true };
        return AddAsync(expired, cancellationToken);
    }

    private static (long GroupId, long MessageId) GetKey(SentMessage message)
    {
        return (message.Chat.GroupId, message.MessageId);
    }

    private IEnumerable<SentMessage> FindReplies(AgentChat chat)
    {
        return FindMessages(chat.GroupId, SentMessageKind.Reply).Where(x => x.Chat == chat);
    }

    private IReadOnlyList<SentMessage> FindMessages(long groupId, SentMessageKind kind)
    {
        return
        [
            .. GetMessages().Where(x => x.Chat.GroupId == groupId && x.Kind == kind).OrderBy(x => x.MessageId),
        ];
    }

    // Незбережене — першим, з тієї самої причини, що й у FindMessage; воно ж і новіше за збережене з тим самим id.
    private IEnumerable<SentMessage> GetMessages()
    {
        IReadOnlyList<SentMessage> unsaved = [.. _unsaved.Values];
        IReadOnlyList<SentMessage> saved = _store.GetState().Messages;
        return unsaved.UnionBy(saved, GetKey);
    }

    private static SentMessage? FindMessage(IEnumerable<SentMessage> messages, long groupId, long messageId)
    {
        return messages.FirstOrDefault(x => x.MessageId == messageId && x.Chat.GroupId == groupId);
    }
}
