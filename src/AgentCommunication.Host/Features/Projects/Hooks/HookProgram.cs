namespace AgentCommunication.Host.Features.Projects.Hooks;

/// <summary>Програма команд, яку викликають хуки: лежить поруч із фоновим процесом.</summary>
internal static class HookProgram
{
    private const string UnixFileName = "AgentCommunication.Cli";
    private const string WindowsFileName = "AgentCommunication.Cli.exe";

    private static readonly char[] PathSeparators = ['/', '\\'];

    public static string FindProgramPath()
    {
        string fileName = OperatingSystem.IsWindows() ? WindowsFileName : UnixFileName;
        return Path.Combine(AppContext.BaseDirectory, fileName);
    }

    // Саме за назвою файлу, а не за повним шляхом: після перенесення утиліти старий запис треба впізнати й замінити.
    public static bool IsProgram(string path)
    {
        string fileName = path.Split(PathSeparators)[^1];
        return fileName.Equals(UnixFileName, StringComparison.OrdinalIgnoreCase)
            || fileName.Equals(WindowsFileName, StringComparison.OrdinalIgnoreCase);
    }
}
