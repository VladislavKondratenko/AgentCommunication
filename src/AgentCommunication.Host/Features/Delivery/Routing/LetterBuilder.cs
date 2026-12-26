using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Claims.Sending;
using AgentCommunication.Host.Features.Delivery.Inbox;
using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Host.Features.Delivery.Routing;

internal sealed class LetterBuilder : ILetterBuilder
{
    private readonly ISentMessageLog _sentMessages;
    private readonly ITaskMessageParser _taskParser;
    private readonly IClaimLetterBuilder _claimLetterBuilder;

    public LetterBuilder(
        ISentMessageLog sentMessages, ITaskMessageParser taskParser, IClaimLetterBuilder claimLetterBuilder)
    {
        _sentMessages = sentMessages;
        _taskParser = taskParser;
        _claimLetterBuilder = claimLetterBuilder;
    }

    public IReadOnlyList<Letter> BuildLetters(GroupMessage message, RoutingContext context)
    {
        // Стікер, відео чи геолокація без підпису агентові нічого не скажуть, а токени забрали б (X52).
        if (message.Attachment is { Kind: AttachmentKind.Other } && string.IsNullOrWhiteSpace(message.Text))
        {
            return [];
        }

        SentMessage? target = FindReplyTarget(message);
        if (_taskParser.Parse(message) is not null)
        {
            Letter task = context.BuildLetter(message, InboxMessageKind.Task);
            return [task with { SessionId = target?.Chat.SessionId }];
        }

        if (target is not null)
        {
            return BuildReplies(message, target, context);
        }

        IReadOnlyList<Letter> claimLetters = _claimLetterBuilder.BuildLetters(message, context);
        return claimLetters.Count > 0 ? claimLetters : BuildUnaddressed(message, context);
    }

    private IReadOnlyList<Letter> BuildReplies(GroupMessage message, SentMessage target, RoutingContext context)
    {
        InboxMessageKind kind = target.Kind is SentMessageKind.Claim
            ? InboxMessageKind.ReplyToClaim
            : InboxMessageKind.ReplyToMessage;
        Letter reply = context.BuildLetter(message, kind) with
        {
            SessionId = target.Chat.SessionId,
            SenderId = FindSenderId(message),
        };

        return reply.SessionId == reply.SenderId ? [] : [reply];
    }

    // Чат, якому це писали, невідомий: лист без адресата дістанеться оркестраторові (X44).
    private IReadOnlyList<Letter> BuildUnaddressed(GroupMessage message, RoutingContext context)
    {
        bool isForOwner = context.FindReplyTarget(message)?.AuthorId == context.OwnerId;
        if (AgentMark.IsMarked(message.Text))
        {
            // Агенти власника домовляються між собою самі: будити оркестратора їхніми словами — марна витрата токенів.
            bool isForeign = message.AuthorId != context.OwnerId;
            return isForOwner && isForeign ? [context.BuildLetter(message, InboxMessageKind.ReplyToMessage)] : [];
        }

        return isForOwner || message.ReplyToId is null
            ? [context.BuildLetter(message, InboxMessageKind.PersonMessage)]
            : [];
    }

    private string? FindSenderId(GroupMessage message)
    {
        return _sentMessages.FindMessage(message.GroupId, message.Id)?.Chat.SessionId;
    }

    private SentMessage? FindReplyTarget(GroupMessage message)
    {
        return message.ReplyToId is long targetId
            ? _sentMessages.FindMessage(message.GroupId, targetId)
            : null;
    }
}
