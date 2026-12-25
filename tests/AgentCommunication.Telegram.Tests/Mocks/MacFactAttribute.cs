using Xunit;

namespace AgentCommunication.Telegram.Tests.Mocks;

/// <summary>Keychain є лише в macOS.</summary>
public sealed class MacFactAttribute : FactAttribute
{
    public MacFactAttribute()
    {
        if (OperatingSystem.IsMacOS() is false)
        {
            Skip = "Потрібна macOS: запустіть цей тест на Mac.";
        }
    }
}
