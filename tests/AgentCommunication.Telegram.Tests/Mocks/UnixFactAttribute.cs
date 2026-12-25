using Xunit;

namespace AgentCommunication.Telegram.Tests.Mocks;

/// <summary>Права власника, групи й решти є лише в Unix-системах.</summary>
public sealed class UnixFactAttribute : FactAttribute
{
    public UnixFactAttribute()
    {
        if (OperatingSystem.IsWindows())
        {
            Skip = "Потрібна macOS або Linux: запустіть цей тест на такому комп'ютері.";
        }
    }
}
