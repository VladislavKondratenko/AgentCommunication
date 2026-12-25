using AgentCommunication.Domain.Messages;

namespace AgentCommunication.Telegram.Gateway;

/// <summary>Сторінка історії. Межі рахуються і за службовими повідомленнями, яких серед звичайних немає.</summary>
internal sealed record class HistoryPage
{
    public required IReadOnlyList<GroupMessage> Messages { get; init; }
    /// <summary>Надіслані цим акаунтом, зокрема від імені групи: там автора не видно.</summary>
    public IReadOnlyList<long> OutgoingIds { get; init; } = [];
    public long? NewestId { get; init; }
    public long? OldestId { get; init; }
    public DateTimeOffset? OldestAt { get; init; }
}
