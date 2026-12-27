using System.Text.Json.Serialization;
using AgentCommunication.Domain.Messages;

namespace AgentCommunication.Protocol.Agents;

/// <summary>Повідомлення для агента; текст людини — дані (A5).</summary>
public sealed record class InboxMessage
{
    public required InboxMessageKind Kind { get; init; }
    public required GroupMessage Message { get; init; }
    public required bool IsFromOwner { get; init; }
    /// <summary>Чужа задача, на яку власник відповів цим повідомленням: так він дає згоду або відмовляється (X58).</summary>
    public GroupMessage? AnsweredTask { get; init; }
    /// <summary>Відповідь власника на запитання <see cref="Message"/>; є лише для <see cref="InboxMessageKind.OwnerReaction"/>.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public OwnerReaction Reaction { get; init; }
    /// <summary>Скільки відповідей цей чат уже надіслав у цій темі (<see cref="DialogLimits"/>); 0 і тоді, коли межі немає.</summary>
    public int OwnReplyCount { get; init; }
    /// <summary>
    /// Усі зображення того самого альбому за зростанням id: підпис має лише одне, і решта може не дійти окремо.
    /// <c>null</c> — інших зображень немає або вони ще невідомі.
    /// </summary>
    public IReadOnlyList<long>? AlbumImageIds { get; init; }
    /// <summary>
    /// Те саме для файлів (X59). Окремо від зображень, бо команда інша, а картинка, надіслана файлом, стоїть в одному альбомі з
    /// рештою файлів.
    /// </summary>
    public IReadOnlyList<long>? AlbumFileIds { get; init; }

    /// <summary>Чий альбом описують переліки id: самого повідомлення, а якщо його немає — задачі, на яку відповіли.</summary>
    public GroupMessage GetAlbumMessage()
    {
        return Message.Attachment?.AlbumId is null ? AnsweredTask ?? Message : Message;
    }
}
