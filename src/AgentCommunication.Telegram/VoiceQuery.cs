namespace AgentCommunication.Telegram;

/// <summary>Голосове якого повідомлення розшифрувати.</summary>
public sealed record class VoiceQuery
{
    public required long GroupId { get; init; }
    public required long MessageId { get; init; }
}
