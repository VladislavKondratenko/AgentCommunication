namespace AgentCommunication.Domain.Claims;

/// <summary>Заявка, відновлена з історії групи: Id повідомлення задає черговість (X8).</summary>
public sealed record class Claim
{
    public required long Id { get; init; }
    public required long AuthorId { get; init; }
    public required string AuthorName { get; init; }
    public required ClaimDetails Details { get; init; }
    public required ClaimStatus Status { get; init; }
    public required DateTimeOffset SentAt { get; init; }
    public bool IsEdited { get; init; }
    public bool IsStale { get; init; }
}
