using System.Runtime.Versioning;
using System.Security.Cryptography;

namespace AgentCommunication.Telegram.Secrets.Keychain;

/// <summary>macOS: ключ шифрування в Keychain поточного користувача; створюється за першого звернення.</summary>
[SupportedOSPlatform("macos")]
internal sealed class KeychainKeySource : IEncryptionKeySource
{
    public const string DefaultAccountName = "telegram-session-key";

    private const int KeySize = 32;

    private readonly string _accountName;
    private readonly Lock _keyLock = new();
    private byte[]? _key;

    public KeychainKeySource(string accountName)
    {
        _accountName = accountName;
    }

    public byte[] GetKey()
    {
        lock (_keyLock)
        {
            _key ??= FindKey() ?? CreateKey();
            return _key;
        }
    }

    private static byte[] ReadKey(nint data)
    {
        byte[] key = NativeCoreFoundation.ReadData(data);
        NativeCoreFoundation.ReleaseReference(data);
        return key.Length == KeySize ? key : throw new CryptographicException("The Keychain item has an unexpected size.");
    }

    private static void RequireSuccess(int status)
    {
        if (status != NativeSecurity.Success)
        {
            throw new CryptographicException($"Keychain returned status {status}.");
        }
    }

    private byte[] CreateKey()
    {
        byte[] key = RandomNumberGenerator.GetBytes(KeySize);
        using KeychainQuery query = new(_accountName);
        query.AddData("kSecValueData", key);

        int status = NativeSecurity.AddItem(query.Handle, 0);
        RequireSuccess(status);
        return key;
    }

    private byte[]? FindKey()
    {
        using KeychainQuery query = new(_accountName);
        query.AddConstant("kSecMatchLimit", "kSecMatchLimitOne");
        query.AddTrue("kSecReturnData");

        int status = NativeSecurity.FindItem(query.Handle, out nint data);
        if (status == NativeSecurity.ItemNotFound)
        {
            return null;
        }

        RequireSuccess(status);
        return ReadKey(data);
    }
}
