using System.Runtime.Versioning;
using AgentCommunication.Telegram.Secrets.Keychain;
using AgentCommunication.Telegram.Tests.Mocks;
using Xunit;

namespace AgentCommunication.Telegram.Tests.Secrets.Keychain;

[SupportedOSPlatform("macos")]
public sealed class KeychainKeySourceTests
{
    [MacFact(DisplayName = "Ключ, створений одного разу, читається з Keychain наступним процесом")]
    public void GetKey_WhenCreatedEarlier()
    {
        const int expectedSize = 32;
        using TemporaryKeychainItem item = new();
        KeychainKeySource first = new(item.AccountName);
        KeychainKeySource second = new(item.AccountName);

        byte[] created = first.GetKey();
        byte[] restored = second.GetKey();

        Assert.Equal(expectedSize, created.Length);
        Assert.Equal(created, restored);
    }
}
