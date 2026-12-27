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
    /// Лишає одну задачу замість двох: чужа вже є у відповіді власника, і то в чинній редакції. Без змін повертає той самий
    /// об'єкт.
    /// </summary>
    public static DeliveryState MergeLetters(DeliveryState state, MessageBatch batch)
    {
        HashSet<long?> answeredIds =
        [
            .. state.Letters
                .Where(x => x.GroupId == batch.GroupId && x.Content.AnsweredTask is not null)
                .Select(x => x.Content.AnsweredTask?.Id),
        ];
        if (answeredIds.Count == 0)
        {
            return state;
        }

        IReadOnlyList<Letter> merged =
        [
            .. state.Letters
                .Where(letter => letter.GroupId != batch.GroupId
                    || letter.Content.Kind is not InboxMessageKind.Task
                    || answeredIds.Contains(letter.Content.Message.Id) is false)
                .Select(x => ReplaceTask(x, batch)),
        ];
        return merged.SequenceEqual(state.Letters) ? state : state with { Letters = merged };
    }

    /// <summary>
    /// Чат, якому вже дісталася інша відповідь власника на ту саму задачу: дві відповіді різним чатам означали б, що роботу
    /// зроблять двічі.
    /// </summary>
    public static string? FindHolderId(DeliveryState state, Letter letter)
    {
        if (letter.Content.AnsweredTask is not GroupMessage task)
        {
            return null;
        }

        return state.Letters
            .Where(x => x.GroupId == letter.GroupId && x.Content.AnsweredTask?.Id == task.Id)
            .Where(x => x.SessionId is not null)
            .OrderBy(x => x.Content.Message.Id)
            .Select(x => x.SessionId)
            .FirstOrDefault();
    }

    // Власник міг погодитися на попередню редакцію: за часом зміни агент побачить, що треба перепитати.
    private static Letter ReplaceTask(Letter letter, MessageBatch batch)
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
}
