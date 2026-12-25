namespace AgentCommunication.Telegram.Gateway;

/// <summary>Одна сторінка історії, старша за вказане повідомлення.</summary>
internal sealed record class HistoryPageQuery
{
    public required long GroupId { get; init; }
    /// <summary>Нуль — від найновішого.</summary>
    public required long BeforeId { get; init; }
    public required int Limit { get; init; }
}
