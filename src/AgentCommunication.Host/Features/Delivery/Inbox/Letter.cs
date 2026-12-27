using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Host.Features.Delivery.Inbox;

/// <summary>
/// Непрочитане повідомлення. Задача без досяжного адресата — у черзі: її призначать досяжному чатові або забере
/// перший, що звернеться (X23, X43). Якщо в групі є оркестратор, чинного адресата визначає ILetterRecipientFinder (X44).
/// </summary>
internal sealed record class Letter
{
    public required long GroupId { get; init; }
    public string? SessionId { get; init; }
    /// <summary>Чат цього комп'ютера, що написав повідомлення: сам собі він його не отримує.</summary>
    public string? SenderId { get; init; }
    /// <summary>Задачу чат отримав із черги, а не у відповідь на своє повідомлення: оркестратор її забирає.</summary>
    public bool IsFromQueue { get; init; }
    /// <summary>Коли задача дісталася чатові; <c>null</c> — ще нікому або лист записала бета 6, яка цього не зберігала.</summary>
    public DateTimeOffset? AssignedAt { get; init; }
    /// <summary>
    /// Чужу задачу, на яку тут відповів власник, ще ніхто не читав: якщо відповідь видалять, задача повернеться у скриньку (X58).
    /// </summary>
    public bool HasUnreadTask { get; init; }
    public required InboxMessage Content { get; init; }

    /// <summary>Записує час призначення задачі, яку адресовано чатові й для якої його ще не записано.</summary>
    public Letter MarkAssigned(DateTimeOffset now)
    {
        bool isUnmarked = Content.Kind is InboxMessageKind.Task && SessionId is not null && AssignedAt is null;
        return isUnmarked ? this with { AssignedAt = now } : this;
    }

    /// <summary>Лист без власного адресата, який може прочитати лише оркестратор; задача натомість чекає в черзі.</summary>
    public bool IsForOrchestrator()
    {
        return SessionId is null && Content.Kind is not InboxMessageKind.Task;
    }
}
