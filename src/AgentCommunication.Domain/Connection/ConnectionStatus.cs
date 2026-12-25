namespace AgentCommunication.Domain.Connection;

/// <summary>Стан з'єднання для вікна. QR-посилання — секрет: у логи й термінал агента не виводити (A15).</summary>
public sealed record class ConnectionStatus
{
    public required ConnectionState State { get; init; }
    public string? QrLoginUrl { get; init; }
    public string? AccountName { get; init; }
    public long? UserId { get; init; }
    public string? MaskedApiId { get; init; }
    public string? ErrorText { get; init; }

    // Типовий ToString запису надрукував би QR-посилання (A10).
    public override string ToString() => $"{nameof(ConnectionStatus)} {State}";
}
