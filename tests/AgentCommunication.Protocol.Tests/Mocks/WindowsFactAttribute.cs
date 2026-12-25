using Xunit;

namespace AgentCommunication.Protocol.Tests.Mocks;

/// <summary>Тест прав доступу до каналу, які є лише у Windows.</summary>
[AttributeUsage(AttributeTargets.Method)]
internal sealed class WindowsFactAttribute : FactAttribute
{
    public WindowsFactAttribute()
    {
        if (OperatingSystem.IsWindows() is false)
        {
            Skip = "Потрібні права доступу Windows: запустіть тест у Windows";
        }
    }
}
