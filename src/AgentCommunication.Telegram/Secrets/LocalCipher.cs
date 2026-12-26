namespace AgentCommunication.Telegram.Secrets;

internal sealed class LocalCipher : ILocalCipher
{
    private readonly ISecretCipher _cipher;

    public LocalCipher(ISecretCipher cipher)
    {
        _cipher = cipher;
    }

    public byte[] Encode(byte[] secret) => _cipher.Encode(secret);
    public byte[] Decode(byte[] encoded) => _cipher.Decode(encoded);
}
