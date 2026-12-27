using AgentCommunication.Host.Features.Claims;
using AgentCommunication.Host.Features.Claims.History;
using AgentCommunication.Telegram;

namespace AgentCommunication.Host.Features.Delivery.Inbox;

internal sealed class LetterCleaner : ILetterCleaner
{
    private readonly TimeProvider _timeProvider;

    public LetterCleaner(TimeProvider timeProvider)
    {
        _timeProvider = timeProvider;
    }

    public DeliveryState RemoveMessage(DeliveryState state, GroupEvent deletion)
    {
        IReadOnlyList<Letter> remaining =
        [
            .. state.Letters.Where(x => x.GroupId != deletion.GroupId || IsAbout(x, deletion.MessageId) is false),
        ];
        return remaining.Count == state.Letters.Count ? state : state with { Letters = remaining };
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
            Letters =
            [
                .. state.Letters
                    .Where(x => groupIds.Contains(x.GroupId) && x.Content.Message.SentAt >= oldest)
                    .Where(x => x.IsForOrchestrator() is false || orchestratedIds.Contains(x.GroupId)),
            ],
        };

        // Той самий об'єкт означає «без змін»: інакше файл переписувався б кожні кілька секунд.
        bool isUnchanged = cleaned.Positions.Count == state.Positions.Count
            && cleaned.Chats.Count == state.Chats.Count
            && cleaned.Orchestrators.Count == state.Orchestrators.Count
            && cleaned.Letters.Count == state.Letters.Count;
        return isUnchanged ? state : cleaned;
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
