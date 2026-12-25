using AgentCommunication.Host.Features.Claims.Storage;

namespace AgentCommunication.Host.Features.Delivery.Inbox;

/// <summary>
/// Стан доставки. Позиції груп і листи лежать в одному файлі навмисно: один запис не дає ні загубити, ні подвоїти лист.
/// </summary>
internal sealed record class DeliveryState : IStoredState
{
    public static string FileName => "delivery.json";

    public IReadOnlyList<HandledPosition> Positions { get; init; } = [];
    public IReadOnlyList<ChatPresence> Chats { get; init; } = [];
    public IReadOnlyList<Letter> Letters { get; init; } = [];
}
