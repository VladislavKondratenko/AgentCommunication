using System.Diagnostics;

namespace AgentCommunication.Protocol.Versions;

/// <summary>Версія встановленої утиліти, як у назві релізу: 0.1.0-beta.6. Вікно, команди й Host збираються з однією.</summary>
public static class ProgramVersion
{
    private const string LibraryName = "AgentCommunication.Protocol.dll";
    private const char BuildSeparator = '+';

    /// <summary>Версія запущеної програми, а не файла: після оновлення на диску може лежати вже інший.</summary>
    public static string Current { get; } = Read(AppContext.BaseDirectory);

    private static string Read(string programFolder)
    {
        string path = Path.Combine(programFolder, LibraryName);
        FileVersionInfo info = FileVersionInfo.GetVersionInfo(path);
        string version = info.ProductVersion ?? string.Empty;

        // Після «+» збирання дописує коміт.
        return version.Split(BuildSeparator)[0];
    }
}
