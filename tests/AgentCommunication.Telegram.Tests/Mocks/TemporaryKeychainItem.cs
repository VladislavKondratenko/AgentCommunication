using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using AgentCommunication.Telegram.Secrets.Keychain;

namespace AgentCommunication.Telegram.Tests.Mocks;

/// <summary>Окремий запис Keychain, якого після тесту не лишається; справжнього ключа утиліти тест не торкається.</summary>
[SupportedOSPlatform("macos")]
internal sealed class TemporaryKeychainItem : IDisposable
{
    private const string Library = "/System/Library/Frameworks/Security.framework/Security";

    public string AccountName { get; } = $"test-{Guid.NewGuid():N}";

    public void Dispose()
    {
        using KeychainQuery query = new(AccountName);
        _ = DeleteItem(query.Handle);
    }

    [DllImport(Library, EntryPoint = "SecItemDelete")]
    private static extern int DeleteItem(nint query);
}
