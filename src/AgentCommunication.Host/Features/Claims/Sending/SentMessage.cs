namespace AgentCommunication.Host.Features.Claims.Sending;

/// <summary>Зв'язок «повідомлення групи — чат, що його надіслав»: з історії групи його не відновити.</summary>
internal sealed record class SentMessage
{
    public required AgentChat Chat { get; init; }
    public required long MessageId { get; init; }
    public required SentMessageKind Kind { get; init; }
    public required DateTimeOffset SentAt { get; init; }
    // Не required і не окремий вид: стан без цього поля читається, а старша версія читає новий стан.
    public bool IsAgreement { get; init; }
}
