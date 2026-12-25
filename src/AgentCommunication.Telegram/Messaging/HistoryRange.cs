namespace AgentCommunication.Telegram.Messaging;

/// <summary>Межі читання історії; повідомлення мають задовольняти обидві.</summary>
internal sealed record class HistoryRange
{
    public required long GroupId { get; init; }
    public required DateTimeOffset Since { get; init; }
    public required long AfterId { get; init; }
}
