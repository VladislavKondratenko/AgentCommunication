using System.Security.Cryptography;
using AgentCommunication.Telegram;

namespace AgentCommunication.Host.Tests.Features.Delivery.Mocks;

/// <summary>Оборотна заміна байтів із міткою: чуже й пошкоджене відхиляє, як справжній шифр. Keychain не чіпає (T5).</summary>
internal sealed class FakeCipher : ILocalCipher
{
    private const byte Mask = 0x5A;
    private const byte Mark = 0xA7;

    public byte[] Encode(byte[] secret)
    {
        return [Mark, .. secret.Select(ToggleBits)];
    }

    public byte[] Decode(byte[] encoded)
    {
        if (encoded.FirstOrDefault() != Mark)
        {
            throw new CryptographicException();
        }

        return [.. encoded.Skip(1).Select(ToggleBits)];
    }

    private static byte ToggleBits(byte value) => (byte)(value ^ Mask);
}
