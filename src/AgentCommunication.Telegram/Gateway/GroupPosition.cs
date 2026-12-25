namespace AgentCommunication.Telegram.Gateway;

/// <summary>До якої події групи все прочитано (`pts` у Telegram).</summary>
internal sealed record class GroupPosition
{
    public required long GroupId { get; init; }
    public required int Value { get; init; }
}
