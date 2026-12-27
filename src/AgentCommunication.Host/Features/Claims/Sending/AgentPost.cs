using AgentCommunication.Domain.Messages;
using AgentCommunication.Telegram;

namespace AgentCommunication.Host.Features.Claims.Sending;

/// <summary>Повідомлення, яке чат надсилає в групу свого проєкту.</summary>
internal sealed record class AgentPost
{
    public required AgentChat Chat { get; init; }
    public required StyledText Text { get; init; }
    public required SentMessageKind Kind { get; init; }
    public long? ReplyToId { get; init; }
    public bool IsAgreement { get; init; }
    /// <summary>На це повідомлення чекаємо реакції власника (X63).</summary>
    public bool IsQuestion { get; init; }
    /// <summary>Є зображення — текст стає його підписом.</summary>
    public OutgoingImage? Image { get; init; }
}
