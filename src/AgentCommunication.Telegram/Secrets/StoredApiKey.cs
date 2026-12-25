namespace AgentCommunication.Telegram.Secrets;

/// <summary>Формат ключа всередині зашифрованого файла; далі за сховище не йде (A3).</summary>
internal sealed record class StoredApiKey
{
    public required int ApiId { get; init; }
    public required string ApiHash { get; init; }

    public override string ToString() => nameof(StoredApiKey);
}
