namespace AgentCommunication.Protocol.Channel;

/// <summary>Тека даних утиліти (X25), однакова для всіх її програм. Потрібна ще до складання DI, тож це не сервіс.</summary>
public static class DataFolder
{
    /// <summary>Змінна середовища, що задає іншу теку.</summary>
    public const string OverrideVariable = "AGENTCOMM_DATA_FOLDER";

    private const string DefaultName = ".agentcomm";
    private const UnixFileMode OwnerOnly = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;

    /// <summary>Повний шлях без завершального роздільника; відносний шлях — DomainException.</summary>
    public static string Resolve(string? overridePath)
    {
        if (string.IsNullOrWhiteSpace(overridePath))
        {
            string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            return Path.Combine(profile, DefaultName);
        }

        PathSetting.EnsureFull(overridePath, OverrideVariable);
        string fullPath = Path.GetFullPath(overridePath);

        return Path.TrimEndingDirectorySeparator(fullPath);
    }

    /// <summary>
    /// Створює теку, закриту для інших користувачів: у ній лежить сесія Telegram, тож закритою вона має бути від першого
    /// створення, хто б її не створив.
    /// </summary>
    public static void Create(string path)
    {
        // У Windows профіль і так закритий для інших.
        if (OperatingSystem.IsWindows())
        {
            Directory.CreateDirectory(path);
            return;
        }

        Directory.CreateDirectory(path, OwnerOnly);
    }
}
