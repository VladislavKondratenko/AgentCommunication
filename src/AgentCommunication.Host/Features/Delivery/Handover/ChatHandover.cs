using AgentCommunication.Host.Features.Delivery.Inbox;

namespace AgentCommunication.Host.Features.Delivery.Handover;

/// <summary>Відкриті чати, які процес передає наступній версії (X55). Містить токени: на диск — лише зашифрованим (A10).</summary>
internal sealed record class ChatHandover
{
    /// <summary>Лежить усередині шифру: час файла міг змінити будь-хто.</summary>
    public required DateTimeOffset WrittenAt { get; init; }
    public required IReadOnlyList<ReachableChat> Chats { get; init; }
}
