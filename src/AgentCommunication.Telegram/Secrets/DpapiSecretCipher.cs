using System.Runtime.Versioning;
using System.Security.Cryptography;

namespace AgentCommunication.Telegram.Secrets;

/// <summary>Windows: DPAPI з ключем поточного користувача.</summary>
[SupportedOSPlatform("windows")]
internal sealed class DpapiSecretCipher : ISecretCipher
{
    // Не секрет: лише відрізняє наші дані від даних інших програм того самого користувача.
    private static readonly byte[] Purpose = "AgentCommunication.Telegram"u8.ToArray();

    public byte[] Encode(byte[] secret) => ProtectedData.Protect(secret, Purpose, DataProtectionScope.CurrentUser);
    public byte[] Decode(byte[] encoded) => ProtectedData.Unprotect(encoded, Purpose, DataProtectionScope.CurrentUser);
}
