namespace AgentCommunication.Host.Features.Claims.Sending;

/// <summary>Зв'язок «повідомлення групи — чат, що його надіслав»: з історії групи його не відновити.</summary>
internal sealed record class SentMessage
{
    public required AgentChat Chat { get; init; }
    public required long MessageId { get; init; }
    public required SentMessageKind Kind { get; init; }
    public required DateTimeOffset SentAt { get; init; }
}
