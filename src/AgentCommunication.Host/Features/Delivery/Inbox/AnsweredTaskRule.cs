using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Claims.History;
using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Host.Features.Delivery.Inbox;

/// <summary>Непрочитана відповідь власника на чужу задачу і сама ця задача (X58).</summary>
internal static class AnsweredTaskRule
{
    /// <summary>
    /// Чи видалено задачу, на яку відповів власник. Історія сягає лише вікна, тож задача, старша за все прочитане, могла
    /// просто вийти за його межі.
    /// </summary>
    public static bool IsTaskDeleted(Letter letter, MessageBatch batch)
    {
        return batch.Kind is MessageBatchKind.History
            && letter.Content.AnsweredTask is GroupMessage task
            && batch.Messages.All(x => x.Id != task.Id)
            && batch.Messages.Any(x => x.Id < task.Id)
            && batch.Messages.Any(x => x.Id > task.Id);
    }

    /// <summary>
    /// Оновлює задачі у відповідях власника до чинної редакції й лишає одну задачу замість двох. Без змін повертає той самий
    /// об'єкт.
    /// </summary>
    public static DeliveryState MergeLetters(DeliveryState state, MessageBatch batch)
    {
        IReadOnlyList<Letter> current = [.. state.Letters.Select(x => ReplaceTask(x, batch))];
        DeliveryState updated = current.SequenceEqual(state.Letters) ? state : state with { Letters = current };
        return RemoveAnswered(updated, batch.GroupId);
    }

    /// <summary>
    /// Прибирає чужі задачі, які вже є у відповідях власника, і запам'ятовує у відповіді, що задачі ще не читали. Без змін
    /// повертає той самий об'єкт.
    /// </summary>
    public static DeliveryState RemoveAnswered(DeliveryState state, long groupId)
    {
        IReadOnlyList<Letter> letters = [.. state.Letters.Where(x => x.GroupId == groupId)];
        HashSet<long?> answeredIds =
            [.. letters.Where(x => x.Content.AnsweredTask is not null).Select(x => x.Content.AnsweredTask?.Id)];
        HashSet<Letter> answered =
        [
            .. letters.Where(x => x.Content.Kind is InboxMessageKind.Task && answeredIds.Contains(x.Content.Message.Id)),
        ];
        if (answered.Count == 0)
        {
            return state;
        }

        HashSet<long?> unreadIds = [.. answered.Select(x => x.Content.Message.Id)];
        return state with
        {
            Letters =
            [
                .. state.Letters
                    .Where(x => answered.Contains(x) is false)
                    .Select(letter => letter.GroupId == groupId && unreadIds.Contains(letter.Content.AnsweredTask?.Id)
                        ? letter with { HasUnreadTask = true }
                        : letter),
            ],
        };
    }

    /// <summary>
    /// Чужі задачі, які замінила собою відповідь власника: відповіді не стало, а задачі ще ніхто не читав, тож вона знову
    /// просто чужа. Адресовану іншим окремо не показуємо (X57).
    /// </summary>
    public static IReadOnlyList<Letter> BuildReturnedTasks(IEnumerable<Letter> answers)
    {
        return
        [
            .. answers
                .Where(x => x.HasUnreadTask)
                .Select(x => x.Content.AnsweredTask)
                .OfType<GroupMessage>()
                .Where(x => x.Addressee is not MessageAddressee.Other)
                .DistinctBy(x => x.Id)
                .Select(BuildForeignTask),
        ];
    }

    /// <summary>
    /// Чат, якому вже дісталася інша відповідь власника на ту саму задачу, непрочитана чи прочитана: дві відповіді різним
    /// чатам означали б, що роботу зроблять двічі.
    /// </summary>
    public static string? FindHolderId(DeliveryState state, Letter letter)
    {
        if (letter.Content.AnsweredTask is not GroupMessage task)
        {
            return null;
        }

        string? unreadHolderId = state.Letters
            .Where(x => x.GroupId == letter.GroupId && x.Content.AnsweredTask?.Id == task.Id)
            .Where(x => x.SessionId is not null)
            .OrderBy(x => x.Content.Message.Id)
            .Select(x => x.SessionId)
            .FirstOrDefault();
        return unreadHolderId
            ?? state.TaskHolders.FirstOrDefault(x => x.GroupId == letter.GroupId && x.TaskId == task.Id)?.SessionId;
    }

    /// <summary>
    /// Власник міг погодитися на попередню редакцію: за часом зміни агент побачить, що треба перепитати.
    /// </summary>
    public static Letter ReplaceTask(Letter letter, MessageBatch batch)
    {
        if (letter.GroupId != batch.GroupId || letter.Content.AnsweredTask is not GroupMessage known)
        {
            return letter;
        }

        GroupMessage? current = batch.Messages.FirstOrDefault(x => x.Id == known.Id);
        return current is null || MessageVersion.IsOutdated(current, known)
            ? letter
            : letter with { Content = letter.Content with { AnsweredTask = current } };
    }

    private static Letter BuildForeignTask(GroupMessage task)
    {
        InboxMessage content = new() { Kind = InboxMessageKind.Task, Message = task, IsFromOwner = false };
        return new() { GroupId = task.GroupId, Content = content };
    }
}
