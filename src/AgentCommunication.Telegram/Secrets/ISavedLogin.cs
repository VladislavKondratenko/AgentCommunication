using AgentCommunication.Domain.Connection;

namespace AgentCommunication.Telegram.Secrets;

/// <summary>Збережені ключ застосунку й сесія. Не розшифрувати, не прочитати, не записати — GatewayException із поясненням.</summary>
internal interface ISavedLogin
{
    public bool HasSession { get; }
    public ApiKey? ReadKey();
    public void WriteKey(ApiKey key);
    public byte[]? ReadSession();
    public void WriteSession(byte[] session);
    public void DeleteSession();
}
