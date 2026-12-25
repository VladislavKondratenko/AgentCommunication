using Xunit;

namespace AgentCommunication.Telegram.Tests.Mocks;

/// <summary>DPAPI є лише у Windows.</summary>
public sealed class WindowsFactAttribute : FactAttribute
{
    public WindowsFactAttribute()
    {
        if (OperatingSystem.IsWindows() is false)
        {
            Skip = "Потрібна Windows: запустіть цей тест на комп'ютері з Windows.";
        }
    }
}
