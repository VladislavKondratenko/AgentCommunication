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
            .. state.Letters.Where(
                x => x.GroupId != deletion.GroupId || x.Content.Message.Id != deletion.MessageId),
        ];
        return remaining.Count == state.Letters.Count ? state : state with { Letters = remaining };
    }

    public DeliveryState RemoveObsolete(DeliveryState state, IReadOnlyCollection<long> groupIds)
    {
        DateTimeOffset oldest = _timeProvider.GetUtcNow() - HistoryWindow.Length;
        DeliveryState cleaned = new()
        {
            Positions = [.. state.Positions.Where(x => groupIds.Contains(x.GroupId))],
            Chats = [.. state.Chats.Where(x => groupIds.Contains(x.Chat.GroupId))],
            Letters = [.. state.Letters.Where(x => groupIds.Contains(x.GroupId) && x.Content.Message.SentAt >= oldest)],
        };

        // Той самий об'єкт означає «без змін»: інакше файл переписувався б кожні кілька секунд.
        bool isUnchanged = cleaned.Positions.Count == state.Positions.Count
            && cleaned.Chats.Count == state.Chats.Count
            && cleaned.Letters.Count == state.Letters.Count;
        return isUnchanged ? state : cleaned;
    }
}
