using System.Security.Cryptography;
using System.Text;
using AgentCommunication.Telegram.Secrets;
using NSubstitute;
using Xunit;

namespace AgentCommunication.Telegram.Tests.Secrets;

public sealed class LocalCipherTests
{
    private const int KeySize = 32;
    private const string Secret = "session-token-secret";

    private readonly byte[] _secret = Encoding.UTF8.GetBytes(Secret);

    [Fact(DisplayName = "Зашифроване читається назад, а відкритого тексту в ньому немає")]
    public void Decode_WhenEncoded()
    {
        LocalCipher cipher = CreateCipher();

        byte[] encoded = cipher.Encode(_secret);
        byte[] decoded = cipher.Decode(encoded);

        string text = Encoding.Latin1.GetString(encoded);
        Assert.Equal(_secret, decoded);
        Assert.DoesNotContain(Secret, text, StringComparison.Ordinal);
    }

    [Fact(DisplayName = "Зашифроване чужим ключем не розшифрувати")]
    public void Decode_WhenKeyIsForeign()
    {
        byte[] foreign = CreateCipher().Encode(_secret);
        LocalCipher cipher = CreateCipher();

        Assert.ThrowsAny<CryptographicException>(() => cipher.Decode(foreign));
    }

    private static LocalCipher CreateCipher()
    {
        byte[] key = RandomNumberGenerator.GetBytes(KeySize);
        IEncryptionKeySource keySource = Substitute.For<IEncryptionKeySource>();
        keySource.GetKey().Returns(key);
        return new(new AesGcmSecretCipher(keySource));
    }
}
