namespace AgentCommunication.Telegram.Secrets;

/// <summary>Шифрування, прив'язане до користувача цього комп'ютера: скопійований файл марний.</summary>
internal interface ISecretCipher
{
    public byte[] Encode(byte[] secret);
    public byte[] Decode(byte[] encoded);
}
