namespace AgentCommunication.Domain.Messages;

/// <summary>Частина тексту з власним виглядом; межі — в одиницях UTF-16, як у рядках .NET і в Telegram.</summary>
public sealed record class MessageSpan
{
    public required int Offset { get; init; }
    public required int Length { get; init; }
    public required MessageStyle Style { get; init; }
}
