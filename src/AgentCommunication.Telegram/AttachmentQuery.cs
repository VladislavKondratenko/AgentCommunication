using AgentCommunication.Domain.Messages;

namespace AgentCommunication.Telegram;

/// <summary>Вкладення якого повідомлення завантажити.</summary>
public sealed record class AttachmentQuery
{
    public required long GroupId { get; init; }
    public required long MessageId { get; init; }
    /// <summary>Image або File: вкладення іншого виду не завантажиться, навіть якщо воно є (X52, X59).</summary>
    public required AttachmentKind Kind { get; init; }
}
