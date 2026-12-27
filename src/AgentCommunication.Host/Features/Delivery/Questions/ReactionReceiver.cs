using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Claims.Sending;
using AgentCommunication.Host.Features.Delivery.Inbox;
using AgentCommunication.Protocol.Agents;
using AgentCommunication.Telegram;

namespace AgentCommunication.Host.Features.Delivery.Questions;

internal sealed class ReactionReceiver : IReactionReceiver
{
    private readonly IGroupMessenger _messenger;
    private readonly IChatInbox _inbox;
    private readonly ISentMessageLog _sentMessages;
    private readonly IOpenQuestionFinder _finder;

    public ReactionReceiver(
        IGroupMessenger messenger, IChatInbox inbox, ISentMessageLog sentMessages, IOpenQuestionFinder finder)
    {
        _messenger = messenger;
        _inbox = inbox;
        _sentMessages = sentMessages;
        _finder = finder;
    }

    public async ValueTask LoadReactionsAsync(
        long groupId, IReadOnlyList<OpenQuestion> questions, CancellationToken cancellationToken)
    {
        ReactionQuery query = new() { GroupId = groupId, MessageIds = [.. questions.Select(x => x.Message.Id)] };
        IReadOnlyDictionary<long, OwnerReaction> reactions =
            await _messenger.ReadOwnerReactionsAsync(query, cancellationToken);

        // Доки тривав запит, власник міг відповісти словами, а запитання — зникнути.
        IReadOnlySet<long> openIds = FindOpenIds(groupId);
        foreach (OpenQuestion question in questions.Where(x => openIds.Contains(x.Message.Id)))
        {
            if (reactions.TryGetValue(question.Message.Id, out OwnerReaction reaction))
            {
                await AddAnswerAsync(question, reaction, cancellationToken);
            }
            else if (question.IsExpired)
            {
                await _sentMessages.SetExpiredAsync(question.Source, cancellationToken);
            }
        }
    }

    private IReadOnlySet<long> FindOpenIds(long groupId)
    {
        return _finder.FindQuestions().Where(x => x.Message.GroupId == groupId).Select(x => x.Message.Id).ToHashSet();
    }

    private async ValueTask AddAnswerAsync(
        OpenQuestion question, OwnerReaction reaction, CancellationToken cancellationToken)
    {
        Letter letter = BuildLetter(question, reaction);
        // Спершу лист: збій між записами повторить відповідь, а не загубить її.
        await _inbox.AddReactionAsync(letter, cancellationToken);
        // Лист уже у скриньці: зупинка процесу не має лишити запитання відкритим.
        await _sentMessages.SetAnsweredAsync(question.Source, CancellationToken.None);
    }

    private static Letter BuildLetter(OpenQuestion question, OwnerReaction reaction)
    {
        InboxMessage content = new()
        {
            Kind = InboxMessageKind.OwnerReaction,
            Message = question.Message,
            IsFromOwner = true,
            Reaction = reaction,
        };
        return new()
        {
            GroupId = question.Message.GroupId,
            SessionId = question.Source.Chat.SessionId,
            Content = content,
        };
    }
}
