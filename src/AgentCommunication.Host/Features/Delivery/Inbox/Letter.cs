using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Host.Features.Delivery.Inbox;

/// <summary>
/// Непрочитане повідомлення. Для задачі адресат — чат, що саме чекає; без нього вона в черзі до першого чату проєкту (X23).
/// </summary>
internal sealed record class Letter
{
    public required long GroupId { get; init; }
    public string? SessionId { get; init; }
    public required InboxMessage Content { get; init; }
}
