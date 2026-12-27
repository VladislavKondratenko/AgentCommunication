using AgentCommunication.Domain.Messages;

namespace AgentCommunication.Host.Features.Delivery.Unanswered;

internal sealed class TaskAnswerFinder : ITaskAnswerFinder
{
    private readonly ITaskMessageParser _taskParser;

    public TaskAnswerFinder(ITaskMessageParser taskParser)
    {
        _taskParser = taskParser;
    }

    public bool HasAnswer(GroupMessage task, IReadOnlyList<GroupMessage> history)
    {
        HashSet<long> topicIds = [task.Id, .. FindAlbumIds(task, history)];
        foreach (GroupMessage message in history.OrderBy(x => x.Id))
        {
            if (message.ReplyToId is not long targetId || topicIds.Contains(targetId) is false)
            {
                continue;
            }

            if (message.AuthorId != task.AuthorId || AgentMark.IsMarked(message.Text))
            {
                return true;
            }

            // Автор уточнив задачу: відповідь на уточнення — теж відповідь. Нова задача в темі чекає на свою.
            if (_taskParser.Parse(message) is null)
            {
                topicIds.Add(message.Id);
            }
        }

        return false;
    }

    // Підпис має лише одне повідомлення альбому, а відповісти можна на будь-яке.
    private static IEnumerable<long> FindAlbumIds(GroupMessage task, IReadOnlyList<GroupMessage> history)
    {
        return task.Attachment?.AlbumId is long albumId
            ? history.Where(x => x.AuthorId == task.AuthorId && x.Attachment?.AlbumId == albumId).Select(x => x.Id)
            : [];
    }
}
