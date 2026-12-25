namespace AgentCommunication.Domain.Connection;

/// <summary>Відповідь людини на запит Telegram під час входу; секрет (A10).</summary>
public sealed record class LoginAnswer
{
    public required LoginAnswerKind Kind { get; init; }
    public required string Value { get; init; }

    // Типовий ToString запису надрукував би секрет (A10).
    public override string ToString() => $"{nameof(LoginAnswer)} {Kind}";
}
