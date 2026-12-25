namespace AgentCommunication.Telegram;

/// <summary>Яку частину історії прочитати.</summary>
public sealed record class HistoryQuery
{
    public required long GroupId { get; init; }
    public required DateTimeOffset Since { get; init; }
}
