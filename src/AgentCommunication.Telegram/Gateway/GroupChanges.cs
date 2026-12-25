namespace AgentCommunication.Telegram.Gateway;

/// <summary>Події групи після відомої позиції.</summary>
internal sealed record class GroupChanges
{
    public required IReadOnlyList<GroupEvent> Events { get; init; }
    public required int Position { get; init; }
    public required bool IsFinal { get; init; }
    /// <summary>Розрив завеликий: Telegram віддав лише останні повідомлення.</summary>
    public required bool IsTruncated { get; init; }
}
