using System.Diagnostics;

namespace AgentCommunication.Host.Tests.Features.Projects.Mocks;

/// <summary>Посилання на теку, для якого у Windows не потрібні права адміністратора.</summary>
internal static class FolderLink
{
    // Символьне посилання у Windows потребує прав адміністратора, а junction — ні, і він так само веде назовні.
    public static async Task CreateAsync(string link, string target)
    {
        if (OperatingSystem.IsWindows() is false)
        {
            Directory.CreateSymbolicLink(link, target);
            return;
        }

        string[] arguments = ["/c", "mklink", "/J", link, target];
        ProcessStartInfo startInfo = new("cmd.exe", arguments) { CreateNoWindow = true, RedirectStandardOutput = true };
        using Process? process = Process.Start(startInfo);
        await (process?.WaitForExitAsync() ?? Task.CompletedTask);
    }
}
