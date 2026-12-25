namespace AgentCommunication.Telegram.Secrets;

/// <summary>Зашифровані секрети на диску; один інтерфейс для всіх систем (X19).</summary>
internal interface ISecretStore
{
    public bool HasSecret(SecretKind kind);
    /// <summary>Немає секрету — null; не розшифрувати — CryptographicException.</summary>
    public byte[]? ReadSecret(SecretKind kind);
    public void WriteSecret(SecretKind kind, byte[] value);
    public void DeleteSecret(SecretKind kind);
}
