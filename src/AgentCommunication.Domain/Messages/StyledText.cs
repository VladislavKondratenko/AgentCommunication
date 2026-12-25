namespace AgentCommunication.Domain.Messages;

/// <summary>
/// Текст повідомлення й вигляд його частин. Вигляд не є частиною тексту, тож на розбір заявок не впливає (X40).
/// </summary>
public sealed record class StyledText
{
    public required string Text { get; init; }
    public IReadOnlyList<MessageSpan> Spans { get; init; } = [];
}
