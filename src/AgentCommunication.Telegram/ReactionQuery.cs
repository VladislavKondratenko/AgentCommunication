namespace AgentCommunication.Telegram;

/// <summary>На яких повідомленнях групи шукати реакцію власника.</summary>
public sealed record class ReactionQuery
{
    public required long GroupId { get; init; }
    public required IReadOnlyList<long> MessageIds { get; init; }
}
