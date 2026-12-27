using AgentCommunication.Domain.Claims;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Claims.History;
using AgentCommunication.Host.Features.Claims.Sending;
using AgentCommunication.Host.Resources;

namespace AgentCommunication.Host.Features.Claims.Dialog;

internal sealed class DialogLimiter : IDialogLimiter
{
    private readonly IGroupHistory _history;
    private readonly ISentMessageLog _sentMessages;
    private readonly ITopicReplyCounter _counter;

    public DialogLimiter(IGroupHistory history, ISentMessageLog sentMessages, ITopicReplyCounter counter)
    {
        _history = history;
        _sentMessages = sentMessages;
        _counter = counter;
    }

    public async ValueTask CheckLimitAsync(AgentPost reply, CancellationToken cancellationToken)
    {
        if (reply.ReplyToId is not long targetId)
        {
            return;
        }

        IReadOnlyList<GroupMessage> history = await _history.GetMessagesAsync(reply.Chat.GroupId, cancellationToken);
        IReadOnlySet<long> replyIds = reply.IsAgreement
            ? _sentMessages.FindAgreementIds(reply.Chat)
            : _sentMessages.FindReplyIds(reply.Chat);
        int limit = reply.IsAgreement ? DialogLimits.MaximumAgreements : DialogLimits.MaximumReplies;
        OwnReplies own = BuildOwnReplies(reply.Chat, replyIds);
        if (_counter.CountReplies(history, targetId, own) >= limit)
        {
            string message = BuildRefusal(reply);
            throw new DomainException(ErrorCode.DialogFinished, message);
        }
    }

    public int CountReplies(AgentChat chat, long messageId)
    {
        IReadOnlyList<GroupMessage> history = _history.FindLoadedMessages(chat.GroupId) ?? [];
        IReadOnlySet<long> replyIds = _sentMessages.FindReplyIds(chat);
        OwnReplies own = BuildOwnReplies(chat, replyIds);
        return _counter.CountReplies(history, messageId, own);
    }

    // Запитання будь-якого чату групи: письмова відповідь власника теж починає лік знову всім чатам теми.
    private OwnReplies BuildOwnReplies(AgentChat chat, IReadOnlySet<long> replyIds)
    {
        return new()
        {
            ReplyIds = replyIds,
            AnsweredQuestionIds = _sentMessages.FindAnsweredQuestionIds(chat.GroupId),
        };
    }

    private static string BuildRefusal(AgentPost reply)
    {
        return reply.IsAgreement
            ? Texts.Claims_AgreementAlreadySent
            : Texts.Format(Texts.Claims_DialogFinished, DialogLimits.MaximumReplies);
    }
}
