using System.Runtime.InteropServices;

namespace AgentCommunication.Desktop.Features.Shell.Instances;

// Windows дозволяє вийти наперед лише програмі, з якою людина щойно працювала, а це другий запуск, не перший.
internal static class ForegroundPermission
{
    private const string Library = "user32.dll";
    private const int AnyProcess = -1;

    public static void Grant()
    {
        if (OperatingSystem.IsWindows())
        {
            // Відмова не заважає: вікно тоді з'явиться, але без фокуса.
            _ = GrantForeground(AnyProcess);
        }
    }

    [DllImport(Library, EntryPoint = "AllowSetForegroundWindow")]
    private static extern bool GrantForeground(int processId);
}
