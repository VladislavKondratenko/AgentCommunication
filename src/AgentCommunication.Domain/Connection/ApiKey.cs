namespace AgentCommunication.Domain.Connection;

/// <summary>Ключ застосунку Telegram; секрет (A10).</summary>
public sealed record class ApiKey
{
    public required int ApiId { get; init; }
    public required string ApiHash { get; init; }

    // Типовий ToString запису надрукував би секрет (A10).
    public override string ToString() => nameof(ApiKey);
}
