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
        IReadOnlySet<long> limitedIds = reply.IsAgreement
            ? _sentMessages.FindAgreementIds(reply.Chat)
            : _sentMessages.FindReplyIds(reply.Chat);
        int limit = reply.IsAgreement ? DialogLimits.MaximumAgreements : DialogLimits.MaximumReplies;
        if (_counter.CountReplies(history, targetId, limitedIds) >= limit)
        {
            string message = BuildRefusal(reply);
            throw new DomainException(ErrorCode.DialogFinished, message);
        }
    }

    public int CountReplies(AgentChat chat, long messageId)
    {
        IReadOnlyList<GroupMessage> history = _history.FindLoadedMessages(chat.GroupId) ?? [];
        IReadOnlySet<long> ownReplyIds = _sentMessages.FindReplyIds(chat);
        return _counter.CountReplies(history, messageId, ownReplyIds);
    }

    private static string BuildRefusal(AgentPost reply)
    {
        return reply.IsAgreement
            ? Texts.Claims_AgreementAlreadySent
            : Texts.Format(Texts.Claims_DialogFinished, DialogLimits.MaximumReplies);
    }
}
