namespace AgentCommunication.Host.Features.Claims.Sending;

/// <summary>Зв'язок «повідомлення групи — чат, що його надіслав»: з історії групи його не відновити.</summary>
internal sealed record class SentMessage
{
    public required AgentChat Chat { get; init; }
    public required long MessageId { get; init; }
    public required SentMessageKind Kind { get; init; }
    public required DateTimeOffset SentAt { get; init; }
    // Не required і не окремі види: стан без цих полів читається, а старша версія читає новий стан.
    public bool IsAgreement { get; init; }
    public bool IsQuestion { get; init; }
    /// <summary>Відповідь власника вже у скриньці: перша остаточна, тож удруге її не шукаємо (X63).</summary>
    public bool IsAnswered { get; init; }
    /// <summary>
    /// Строк відповіді минув, і після цього реакції ще раз успішно прочитано (X63). Окремо від <see cref="IsAnswered"/>:
    /// власник нічого не сказав, тож лік відповідей (X45) триває.
    /// </summary>
    public bool IsExpired { get; init; }
}
