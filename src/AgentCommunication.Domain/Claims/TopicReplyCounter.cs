using AgentCommunication.Domain.Messages;

namespace AgentCommunication.Domain.Claims;

internal sealed class TopicReplyCounter : ITopicReplyCounter
{
    private readonly IClaimMessageParser _parser;

    public TopicReplyCounter(IClaimMessageParser parser)
    {
        _parser = parser;
    }

    public int CountReplies(IReadOnlyList<GroupMessage> history, long targetId, OwnReplies own)
    {
        const int noReplies = 0;
        const long noMessages = 0;
        GroupMessage? target = history.FirstOrDefault(x => x.Id == targetId);
        if (target is null || AgentMark.IsMarked(target.Text) is false)
        {
            return noReplies;
        }

        IReadOnlyList<GroupMessage> topic = FindTopic(history, targetId);
        long lastAnswerId = topic
            .Where(x => AgentMark.IsMarked(x.Text) is false || own.AnsweredQuestionIds.Contains(x.Id))
            .Select(x => x.Id)
            .DefaultIfEmpty(noMessages)
            .Max();

        return topic.Count(x => x.Id > lastAnswerId && own.ReplyIds.Contains(x.Id) && IsClosing(x) is false);
    }

    private static IReadOnlyList<GroupMessage> FindTopic(IReadOnlyList<GroupMessage> history, long targetId)
    {
        Dictionary<long, long> rootIds = [];
        foreach (GroupMessage message in history.OrderBy(x => x.Id))
        {
            rootIds[message.Id] = FindRootId(message, rootIds);
        }

        long topicId = rootIds[targetId];
        return [.. history.Where(x => rootIds[x.Id] == topicId)];
    }

    // Відповідь завжди новіша за ціль: посилання вперед чи на себе хибне, і без цієї умови могло б утворити цикл.
    private static long FindRootId(GroupMessage message, Dictionary<long, long> rootIds)
    {
        if (message.ReplyToId is not long parentId || parentId >= message.Id)
        {
            return message.Id;
        }

        // Видалений корінь усе одно об'єднує відповіді під собою в одну тему.
        return rootIds.GetValueOrDefault(parentId, parentId);
    }

    private bool IsClosing(GroupMessage message)
    {
        return _parser.ParseClosing(message.Text) is not ClaimClosingKind.None;
    }
}
