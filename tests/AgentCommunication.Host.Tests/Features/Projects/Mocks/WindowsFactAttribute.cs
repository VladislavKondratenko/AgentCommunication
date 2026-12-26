using Xunit;

namespace AgentCommunication.Host.Tests.Features.Projects.Mocks;

/// <summary>Тест блокування файлів чи DPAPI: на Unix відкритий файл стерти можна, а шифру Windows немає.</summary>
[AttributeUsage(AttributeTargets.Method)]
internal sealed class WindowsFactAttribute : FactAttribute
{
    public WindowsFactAttribute()
    {
        if (OperatingSystem.IsWindows() is false)
        {
            Skip = "Потрібні блокування відкритих файлів і DPAPI: запустіть тест у Windows";
        }
    }
}
