using AgentCommunication.Domain.Connection;
using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Claims.History;
using AgentCommunication.Host.Features.Claims.Sending;
using AgentCommunication.Telegram;

namespace AgentCommunication.Host.Features.Delivery.Questions;

internal sealed class OpenQuestionFinder : IOpenQuestionFinder
{
    // Один запит на групу; довший перелік Telegram міг би не прийняти. Найновіші важливіші: їх власник бачить першими.
    private const int MaximumCount = 100;

    // X63: давніше запитання вже навряд чи актуальне, а кожне перечитування — звернення до Telegram.
    private static readonly TimeSpan AnswerPeriod = TimeSpan.FromDays(3);

    private readonly ITelegramConnection _connection;
    private readonly ISentMessageLog _sentMessages;
    private readonly IGroupHistory _history;
    private readonly TimeProvider _timeProvider;

    public OpenQuestionFinder(
        ITelegramConnection connection, ISentMessageLog sentMessages, IGroupHistory history, TimeProvider timeProvider)
    {
        _connection = connection;
        _sentMessages = sentMessages;
        _history = history;
        _timeProvider = timeProvider;
    }

    public IReadOnlyList<OpenQuestion> FindQuestions()
    {
        ConnectionStatus status = _connection.Status;
        if (status.State is not ConnectionState.Connected || status.UserId is not long ownerId)
        {
            return [];
        }

        return
        [
            .. _sentMessages.FindOpenQuestions()
                .GroupBy(x => x.Chat.GroupId)
                .SelectMany(group => FindInGroup(group, ownerId)),
        ];
    }

    private IEnumerable<OpenQuestion> FindInGroup(IGrouping<long, SentMessage> sources, long ownerId)
    {
        IReadOnlyList<GroupMessage> history = _history.FindLoadedMessages(sources.Key) ?? [];
        IReadOnlySet<long> repliedIds = FindRepliedIds(history, ownerId);
        DateTimeOffset since = _timeProvider.GetUtcNow() - AnswerPeriod;
        // Після зміни акаунта «власна» реакція належала б уже іншій людині, ніж та, кого питали.
        IEnumerable<GroupMessage> ownMessages = history.Where(x => x.AuthorId == ownerId && repliedIds.Contains(x.Id) is false);
        return sources
            .Join(
                ownMessages,
                source => source.MessageId,
                message => message.Id,
                (source, message) => new OpenQuestion
                {
                    Source = source,
                    Message = message,
                    IsExpired = source.SentAt < since,
                })
            .OrderByDescending(x => x.Message.Id)
            .Take(MaximumCount)
            .Reverse();
    }

    // Письмова відповідь приходить чатові звичайним листом і важить більше: 👍 після «ні» не має стати згодою.
    private static IReadOnlySet<long> FindRepliedIds(IReadOnlyList<GroupMessage> history, long ownerId)
    {
        return history
            .Where(x => x.AuthorId == ownerId && AgentMark.IsMarked(x.Text) is false)
            .Select(x => x.ReplyToId)
            .OfType<long>()
            .ToHashSet();
    }
}
