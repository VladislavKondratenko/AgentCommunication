using System.Security.Cryptography;

namespace AgentCommunication.Telegram.Secrets;

/// <summary>AES-GCM: одноразове число, мітка цілісності, шифротекст — у такому порядку.</summary>
internal sealed class AesGcmSecretCipher : ISecretCipher
{
    private static readonly int NonceSize = AesGcm.NonceByteSizes.MaxSize;
    private static readonly int TagSize = AesGcm.TagByteSizes.MaxSize;

    private readonly IEncryptionKeySource _keySource;

    public AesGcmSecretCipher(IEncryptionKeySource keySource)
    {
        _keySource = keySource;
    }

    public byte[] Encode(byte[] secret)
    {
        byte[] nonce = RandomNumberGenerator.GetBytes(NonceSize);
        byte[] tag = new byte[TagSize];
        byte[] encrypted = new byte[secret.Length];

        using AesGcm aes = new(_keySource.GetKey(), TagSize);
        aes.Encrypt(nonce, secret, encrypted, tag);
        return [.. nonce, .. tag, .. encrypted];
    }

    public byte[] Decode(byte[] encoded)
    {
        int headerSize = NonceSize + TagSize;
        if (encoded.Length < headerSize)
        {
            throw new CryptographicException("The encrypted file is too short.");
        }

        byte[] nonce = encoded[..NonceSize];
        byte[] tag = encoded[NonceSize..headerSize];
        byte[] encrypted = encoded[headerSize..];
        byte[] secret = new byte[encrypted.Length];

        using AesGcm aes = new(_keySource.GetKey(), TagSize);
        aes.Decrypt(nonce, encrypted, tag, secret);
        return secret;
    }
}
