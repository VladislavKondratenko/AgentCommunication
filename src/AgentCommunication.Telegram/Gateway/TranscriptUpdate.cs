namespace AgentCommunication.Telegram.Gateway;

/// <summary>Готова розшифровка, що прийшла окремо від відповіді на запит.</summary>
internal sealed record class TranscriptUpdate
{
    public required VoiceQuery Voice { get; init; }
    public required long TranscriptionId { get; init; }
    public required string? Text { get; init; }
}
