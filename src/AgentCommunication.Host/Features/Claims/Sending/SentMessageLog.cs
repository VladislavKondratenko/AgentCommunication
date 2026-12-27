using System.Collections.Concurrent;
using AgentCommunication.Host.Features.Claims.History;
using AgentCommunication.Host.Features.Claims.Storage;

namespace AgentCommunication.Host.Features.Claims.Sending;

internal sealed class SentMessageLog : ISentMessageLog
{
    private readonly IStateStore<SentMessagesState> _store;
    private readonly ConcurrentDictionary<SentMessage, bool> _unsaved = new();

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
        SentMessage? unsaved = FindMessage(_unsaved.Keys, groupId, messageId);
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

    public async ValueTask AddAsync(SentMessage message, CancellationToken cancellationToken)
    {
        _unsaved[message] = true;
        IReadOnlyList<SentMessage> saved = [.. _unsaved.Keys.OrderBy(x => x.MessageId)];
        // Старіших за вікно історії повідомлень утиліта вже не бачить, тож і зв'язок не потрібен.
        DateTimeOffset oldest = message.SentAt - HistoryWindow.Length;
        await _store.UpdateAsync(
            state => state with { Messages = [.. state.Messages.Except(saved).Where(x => x.SentAt >= oldest), .. saved] },
            cancellationToken);

        foreach (SentMessage savedMessage in saved)
        {
            _unsaved.TryRemove(savedMessage, out _);
        }
    }

    private IEnumerable<SentMessage> FindReplies(AgentChat chat)
    {
        return FindMessages(chat.GroupId, SentMessageKind.Reply).Where(x => x.Chat == chat);
    }

    private IReadOnlyList<SentMessage> FindMessages(long groupId, SentMessageKind kind)
    {
        IReadOnlyList<SentMessage> unsaved = [.. _unsaved.Keys];
        IReadOnlyList<SentMessage> saved = _store.GetState().Messages;
        return
        [
            .. unsaved
                .Union(saved)
                .Where(x => x.Chat.GroupId == groupId && x.Kind == kind)
                .OrderBy(x => x.MessageId),
        ];
    }

    private static SentMessage? FindMessage(IEnumerable<SentMessage> messages, long groupId, long messageId)
    {
        return messages.FirstOrDefault(x => x.MessageId == messageId && x.Chat.GroupId == groupId);
    }
}
