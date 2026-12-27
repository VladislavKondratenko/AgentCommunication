using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Claims;
using AgentCommunication.Host.Features.Claims.History;
using AgentCommunication.Telegram;

namespace AgentCommunication.Host.Features.Delivery.Inbox;

internal sealed class LetterCleaner : ILetterCleaner
{
    private readonly ITaskMessageParser _taskParser;
    private readonly TimeProvider _timeProvider;

    public LetterCleaner(ITaskMessageParser taskParser, TimeProvider timeProvider)
    {
        _taskParser = taskParser;
        _timeProvider = timeProvider;
    }

    public DeliveryState RemoveMessage(DeliveryState state, GroupEvent deletion)
    {
        long messageId = deletion.MessageId;
        IReadOnlyList<Letter> affected =
            [.. state.Letters.Where(x => x.GroupId == deletion.GroupId && IsAbout(x, messageId))];
        if (affected.Count == 0)
        {
            return state;
        }

        IEnumerable<Letter> deleted = affected.Where(x => x.Content.Message.Id == messageId);
        IReadOnlyList<Letter> returned = AnsweredTaskRule.BuildReturnedTasks(deleted);
        // Відповідь, що сама є задачею власника, лишається чинною й без чужої.
        IEnumerable<Letter> independent = affected
            .Where(x => x.Content.Message.Id != messageId && _taskParser.Parse(x.Content.Message) is not null)
            .Select(ClearAnsweredTask);
        DeliveryState cleaned = state with
        {
            Letters = [.. state.Letters.Except(affected), .. independent, .. returned],
        };
        return AnsweredTaskRule.RemoveAnswered(cleaned, deletion.GroupId);
    }

    public DeliveryState RemoveRead(DeliveryState state, IReadOnlyList<Letter> letters, AgentChat chat)
    {
        DateTimeOffset now = _timeProvider.GetUtcNow();
        HashSet<long> taskIds = [.. letters.Select(x => x.Content.AnsweredTask).OfType<GroupMessage>().Select(x => x.Id)];
        DeliveryState remaining = state with { Letters = [.. state.Letters.Except(letters)] };
        if (taskIds.Count == 0)
        {
            return remaining;
        }

        IEnumerable<TaskHolder> known =
            state.TaskHolders.Where(x => x.GroupId != chat.GroupId || taskIds.Contains(x.TaskId) is false);
        IEnumerable<TaskHolder> added = taskIds
            .Order()
            .Select(x => new TaskHolder { GroupId = chat.GroupId, TaskId = x, SessionId = chat.SessionId, ReadAt = now });
        return remaining with { TaskHolders = [.. known, .. added] };
    }

    public DeliveryState RemoveObsolete(DeliveryState state, IReadOnlyCollection<long> groupIds)
    {
        DateTimeOffset oldest = _timeProvider.GetUtcNow() - HistoryWindow.Length;
        IReadOnlyList<AgentChat> orchestrators =
        [
            .. state.Orchestrators.Where(x => groupIds.Contains(x.GroupId) && IsSeenSince(state, x, oldest)),
        ];
        HashSet<long> orchestratedIds = [.. orchestrators.Select(x => x.GroupId)];
        DeliveryState cleaned = new()
        {
            Orchestrators = orchestrators,
            Positions = [.. state.Positions.Where(x => groupIds.Contains(x.GroupId))],
            Chats = [.. state.Chats.Where(x => groupIds.Contains(x.Chat.GroupId))],
            TaskHolders = [.. state.TaskHolders.Where(x => groupIds.Contains(x.GroupId) && x.ReadAt >= oldest)],
            Letters =
            [
                .. state.Letters
                    .Where(x => groupIds.Contains(x.GroupId) && x.Content.Message.SentAt >= oldest)
                    .Where(x => x.IsForOrchestrator() is false || orchestratedIds.Contains(x.GroupId)),
            ],
        };

        // Той самий об'єкт означає «без змін»: інакше файл переписувався б кожні кілька секунд.
        return HasSameCounts(cleaned, state) ? state : cleaned;
    }

    private static bool HasSameCounts(DeliveryState cleaned, DeliveryState state)
    {
        return cleaned.Positions.Count == state.Positions.Count
            && cleaned.Chats.Count == state.Chats.Count
            && cleaned.TaskHolders.Count == state.TaskHolders.Count
            && cleaned.Orchestrators.Count == state.Orchestrators.Count
            && cleaned.Letters.Count == state.Letters.Count;
    }

    private static Letter ClearAnsweredTask(Letter letter)
    {
        return letter with { Content = letter.Content with { AnsweredTask = null }, HasUnreadTask = false };
    }

    // Згода на задачу, якої вже немає, не має її запустити (X58).
    private static bool IsAbout(Letter letter, long messageId)
    {
        return letter.Content.Message.Id == messageId || letter.Content.AnsweredTask?.Id == messageId;
    }

    private static bool IsSeenSince(DeliveryState state, AgentChat chat, DateTimeOffset oldest)
    {
        return state.Chats.Any(x => x.Chat == chat && x.LastSeenAt >= oldest);
    }
}
