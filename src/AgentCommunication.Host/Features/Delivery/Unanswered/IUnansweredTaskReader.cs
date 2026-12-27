using AgentCommunication.Domain.Messages;

namespace AgentCommunication.Host.Features.Delivery.Unanswered;

/// <summary>
/// Задачі власника без відповіді — лише з пам'яті, без звернень до Telegram. Чужих тут немає: про них пише комп'ютер
/// їхнього автора, інакше кожен учасник надіслав би своє.
/// </summary>
internal interface IUnansweredTaskReader
{
    /// <summary>За групою, потім за Id. Без зв'язку чи прочитаної історії — порожньо: чи є відповідь, невідомо.</summary>
    public ValueTask<IReadOnlyList<GroupMessage>> GetTasksAsync(CancellationToken cancellationToken);

    /// <summary>Та сама перевірка для однієї задачі за найсвіжішою історією.</summary>
    public bool IsUnanswered(GroupMessage task);
}
