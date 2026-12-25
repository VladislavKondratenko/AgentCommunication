using AgentCommunication.Domain.Messages;
using AgentCommunication.Telegram.Gateway;

namespace AgentCommunication.Telegram.Messaging;

internal sealed class HistoryReader : IHistoryReader
{
    // Більше за раз Telegram не віддає.
    private const int PageSize = 100;

    public async ValueTask<HistorySlice> ReadAsync(
        ITelegramGateway gateway, HistoryRange range, CancellationToken cancellationToken)
    {
        List<GroupMessage> messages = [];
        HashSet<long> outgoingIds = [];
        long? beforeId = 0;
        while (beforeId is not null)
        {
            HistoryPageQuery query = new() { GroupId = range.GroupId, BeforeId = beforeId.Value, Limit = PageSize };
            HistoryPage page = await gateway.ReadHistoryPageAsync(query, cancellationToken);

            IEnumerable<GroupMessage> wanted = page.Messages.Where(message => IsInRange(message, range));
            messages.AddRange(wanted);
            outgoingIds.UnionWith(page.OutgoingIds);
            beforeId = FindNextStart(page, range);
        }

        return new() { Messages = [.. messages.OrderBy(message => message.Id)], OutgoingIds = outgoingIds };
    }

    private static bool IsInRange(GroupMessage message, HistoryRange range) =>
        message.Id > range.AfterId && message.SentAt >= range.Since;

    private static long? FindNextStart(HistoryPage page, HistoryRange range)
    {
        bool hasOlder = page.OldestId > range.AfterId && page.OldestAt >= range.Since;
        return hasOlder ? page.OldestId : null;
    }
}
