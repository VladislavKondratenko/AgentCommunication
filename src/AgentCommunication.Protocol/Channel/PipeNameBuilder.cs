using System.Security.Cryptography;
using System.Text;

namespace AgentCommunication.Protocol.Channel;

/// <summary>Назва каналу для теки даних: у різних тек і різних користувачів вона різна.</summary>
public static class PipeNameBuilder
{
    private const string PipePrefix = "agentcomm-";
    private const string HostSocketName = "host.sock";
    private const string WindowSocketName = "window.sock";
    private const string WindowSuffix = "-window";
    private const string FallbackSocketFolder = "/tmp";
    private const int HashLength = 16;
    // sun_path у macOS — 104 байти разом із завершальним нулем; у Linux межа трохи більша.
    private const int MaximumSocketPathBytes = 103;

    /// <summary>Назва для цієї системи: у Windows — ім'я каналу, у macOS — шлях до сокета.</summary>
    public static string Build(string dataFolder, PipeRole role)
    {
        return OperatingSystem.IsWindows() ? BuildWindowsName(dataFolder, role) : BuildUnixPath(dataFolder, role);
    }

    internal static string BuildWindowsName(string dataFolder, PipeRole role)
    {
        // Диски Windows типово не розрізняють регістру.
        return BuildHashedName(dataFolder.ToUpperInvariant(), role);
    }

    // Сокет лежить у теці даних: вона закрита для інших, тож чужий процес не займе його назви, а система не вичистить,
    // як у /tmp. Повний шлях, бо типово .NET бере TMPDIR, а він у вікна й у термінала агента може різнитися.
    internal static string BuildUnixPath(string dataFolder, PipeRole role)
    {
        string socketName = role == PipeRole.Window ? WindowSocketName : HostSocketName;
        string path = $"{dataFolder}/{socketName}";
        int pathBytes = Encoding.UTF8.GetByteCount(path);

        return pathBytes <= MaximumSocketPathBytes ? path : $"{FallbackSocketFolder}/{BuildHashedName(dataFolder, role)}";
    }

    private static string BuildHashedName(string folderKey, PipeRole role)
    {
        byte[] key = Encoding.UTF8.GetBytes($"{Environment.UserName}\n{folderKey}");
        byte[] hash = SHA256.HashData(key);
        string hashText = Convert.ToHexStringLower(hash);
        // Назва каналу Host без суфікса: її вже знають установлені команди.
        string suffix = role == PipeRole.Window ? WindowSuffix : string.Empty;

        return $"{PipePrefix}{hashText[..HashLength]}{suffix}";
    }
}
