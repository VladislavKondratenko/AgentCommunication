using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Host.Features.Delivery.Inbox;

/// <summary>
/// Непрочитане повідомлення. Задача без досяжного адресата — у черзі: її призначать досяжному чатові або забере
/// перший, що звернеться (X23, X43).
/// </summary>
internal sealed record class Letter
{
    public required long GroupId { get; init; }
    public string? SessionId { get; init; }
    public required InboxMessage Content { get; init; }
}
