namespace AgentCommunication.Telegram.Secrets;

/// <summary>Ключ шифрування файлів; лежить окремо від них.</summary>
internal interface IEncryptionKeySource
{
    public byte[] GetKey();
}
