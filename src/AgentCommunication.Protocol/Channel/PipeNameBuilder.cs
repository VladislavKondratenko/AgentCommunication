using System.Security.Cryptography;
using System.Text;

namespace AgentCommunication.Protocol.Channel;

internal static class PipeNameBuilder
{
    private const string PipePrefix = "agentcomm-";
    private const string SocketFileName = "host.sock";
    private const string FallbackSocketFolder = "/tmp";
    private const int HashLength = 16;
    // sun_path у macOS — 104 байти разом із завершальним нулем; у Linux межа трохи більша.
    private const int MaximumSocketPathBytes = 103;

    public static string BuildWindowsName(string dataFolder)
    {
        // Диски Windows типово не розрізняють регістру.
        return BuildHashedName(dataFolder.ToUpperInvariant());
    }

    // Сокет лежить у теці даних: вона закрита для інших, тож чужий процес не займе його назви, а система не вичистить,
    // як у /tmp. Повний шлях, бо типово .NET бере TMPDIR, а він у вікна й у термінала агента може різнитися.
    public static string BuildUnixPath(string dataFolder)
    {
        string path = $"{dataFolder}/{SocketFileName}";
        int pathBytes = Encoding.UTF8.GetByteCount(path);

        return pathBytes <= MaximumSocketPathBytes ? path : $"{FallbackSocketFolder}/{BuildHashedName(dataFolder)}";
    }

    private static string BuildHashedName(string folderKey)
    {
        byte[] key = Encoding.UTF8.GetBytes($"{Environment.UserName}\n{folderKey}");
        byte[] hash = SHA256.HashData(key);
        string hashText = Convert.ToHexStringLower(hash);

        return $"{PipePrefix}{hashText[..HashLength]}";
    }
}
