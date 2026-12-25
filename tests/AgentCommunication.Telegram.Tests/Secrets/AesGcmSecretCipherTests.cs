using System.Security.Cryptography;
using AgentCommunication.Telegram.Secrets;
using AutoFixture.Xunit2;
using NSubstitute;
using Xunit;

namespace AgentCommunication.Telegram.Tests.Secrets;

public sealed class AesGcmSecretCipherTests
{
    private const int KeySize = 32;

    [Theory(DisplayName = "Зашифроване тим самим ключем читається назад")]
    [AutoData]
    public void Decode_WhenKeyIsSame(byte[] secret)
    {
        AesGcmSecretCipher cipher = CreateCipher();

        byte[] encoded = cipher.Encode(secret);
        byte[] decoded = cipher.Decode(encoded);

        Assert.Equal(secret, decoded);
        Assert.NotEqual(encoded, cipher.Encode(secret));
    }

    [Theory(DisplayName = "Змінений файл не розшифровується")]
    [AutoData]
    public void Decode_WhenContentIsChanged(byte[] secret)
    {
        AesGcmSecretCipher cipher = CreateCipher();
        byte[] encoded = cipher.Encode(secret);
        encoded[^1] ^= 1;

        Assert.ThrowsAny<CryptographicException>(() => cipher.Decode(encoded));
    }

    [Fact(DisplayName = "Обрізаний файл — помилка шифрування, а не вихід за межі масиву")]
    public void Decode_WhenContentIsTooShort()
    {
        AesGcmSecretCipher cipher = CreateCipher();
        byte[] encoded = [1, 2, 3];

        Assert.ThrowsAny<CryptographicException>(() => cipher.Decode(encoded));
    }

    private static AesGcmSecretCipher CreateCipher()
    {
        IEncryptionKeySource keySource = Substitute.For<IEncryptionKeySource>();
        byte[] key = RandomNumberGenerator.GetBytes(KeySize);
        keySource.GetKey().Returns(key);
        return new(keySource);
    }
}
