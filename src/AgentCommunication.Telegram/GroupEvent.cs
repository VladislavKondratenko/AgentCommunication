using AgentCommunication.Domain.Messages;

namespace AgentCommunication.Telegram;

/// <summary>Подія групи; для видалення відомий лише ідентифікатор.</summary>
public sealed record class GroupEvent
{
    public required GroupEventKind Kind { get; init; }
    public required long GroupId { get; init; }
    public required long MessageId { get; init; }
    public GroupMessage? Message { get; init; }
}
