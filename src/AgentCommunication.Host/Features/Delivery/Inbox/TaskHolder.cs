namespace AgentCommunication.Host.Features.Delivery.Inbox;

/// <summary>Чат, що вже прочитав відповідь власника на чужу задачу: наступні відповіді на неї йдуть йому ж (X58).</summary>
internal sealed record class TaskHolder
{
    public required long GroupId { get; init; }
    public required long TaskId { get; init; }
    public required string SessionId { get; init; }
    public required DateTimeOffset ReadAt { get; init; }
}
