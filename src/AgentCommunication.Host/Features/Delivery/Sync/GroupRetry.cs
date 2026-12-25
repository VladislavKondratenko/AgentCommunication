namespace AgentCommunication.Host.Features.Delivery.Sync;

/// <summary>Група, яку не вдалося дочитати: коли пробувати знову.</summary>
internal sealed record class GroupRetry
{
    public required TimeSpan Pause { get; init; }
    public required DateTimeOffset RetryAt { get; init; }
}
