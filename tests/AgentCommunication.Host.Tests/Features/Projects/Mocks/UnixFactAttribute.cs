using Xunit;

namespace AgentCommunication.Host.Tests.Features.Projects.Mocks;

/// <summary>Тест прав файлів, яких у Windows немає.</summary>
[AttributeUsage(AttributeTargets.Method)]
internal sealed class UnixFactAttribute : FactAttribute
{
    public UnixFactAttribute()
    {
        if (OperatingSystem.IsWindows())
        {
            Skip = "Потрібні права файлів Unix: запустіть тест на macOS або Linux";
        }
    }
}
