using AgentCommunication.Domain.Messages;
using AgentCommunication.Telegram;

namespace AgentCommunication.Host.Features.Claims.History;

/// <summary>Історія груп за вікно X25: у пам'яті, доки з'єднання живе; повідомлення впорядковано за Id.</summary>
internal interface IGroupHistory
{
    /// <summary>Лише з пам'яті, без очікування. Історію ще не прочитано — NotConnected, а не порожній список.</summary>
    public IReadOnlyList<GroupMessage> GetLoadedMessages(long groupId);

    /// <summary>Лише з пам'яті, навіть без зв'язку; <c>null</c> — історію ще не прочитано.</summary>
    public IReadOnlyList<GroupMessage>? FindLoadedMessages(long groupId);

    /// <summary>Без мережі, якщо з'єднання живе, а історію вже прочитано.</summary>
    public ValueTask<IReadOnlyList<GroupMessage>> GetMessagesAsync(long groupId, CancellationToken cancellationToken);

    /// <summary>Завжди перечитує групу.</summary>
    public ValueTask<IReadOnlyList<GroupMessage>> FetchMessagesAsync(long groupId, CancellationToken cancellationToken);
    public ValueTask AddAsync(GroupMessage message, CancellationToken cancellationToken);
    public ValueTask ApplyAsync(GroupEvent groupEvent, CancellationToken cancellationToken);

    /// <summary>З'єднання переривалося: прочитане могло застаріти, зокрема й те, що читається саме зараз.</summary>
    public void Reset();

    /// <summary>Забуває групи, яких немає в переліку: їхні події більше не надходять.</summary>
    public void RemoveOtherGroups(IReadOnlyCollection<long> groupIds);
}
