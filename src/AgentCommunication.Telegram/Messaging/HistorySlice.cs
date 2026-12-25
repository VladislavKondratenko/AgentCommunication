using AgentCommunication.Domain.Messages;

namespace AgentCommunication.Telegram.Messaging;

/// <summary>Прочитана частина історії; повідомлення — за зростанням id (A7).</summary>
internal sealed record class HistorySlice
{
    public required IReadOnlyList<GroupMessage> Messages { get; init; }
    /// <summary>Надіслані цим акаунтом, зокрема від імені групи.</summary>
    public required IReadOnlySet<long> OutgoingIds { get; init; }
}
