using AgentCommunication.Host.Features.Delivery.Inbox;

namespace AgentCommunication.Host.Features.Delivery.Wake;

/// <summary>Непрочитане досяжного чату, заради якого його варто будити.</summary>
internal sealed record class ChatMail
{
    public required ReachableChat Chat { get; init; }
    public required IReadOnlyList<Letter> Letters { get; init; }

    /// <summary>Скільки разів чат уже читав скриньку.</summary>
    public required int ReadingCount { get; init; }
}
