using AgentCommunication.Host.Features.Claims.Sending;

namespace AgentCommunication.Host.Features.Claims.Dialog;

/// <summary>Межа відповідей одного чату в одній темі (X45).</summary>
internal interface IDialogLimiter
{
    /// <summary>
    /// Відповідь понад межу — помилка DialogFinished; у заключного підтвердження межа власна (X60). Непрочитана історія
    /// спершу читається.
    /// </summary>
    public ValueTask CheckLimitAsync(AgentPost reply, CancellationToken cancellationToken);

    /// <summary>
    /// Скільки відповідей чат уже надіслав у темі повідомлення: з пам'яті, без мережі. Історію ще не прочитано — 0: це
    /// лише підказка агентові, межу перевіряє надсилання.
    /// </summary>
    public int CountReplies(AgentChat chat, long messageId);
}
