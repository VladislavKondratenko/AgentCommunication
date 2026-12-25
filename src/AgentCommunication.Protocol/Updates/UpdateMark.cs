using AgentCommunication.Protocol.Channel;

namespace AgentCommunication.Protocol.Updates;

internal sealed class UpdateMark : IUpdateMark
{
    public const string FileName = "updating";

    /// <summary>Заміна файлів триває секунди; решта — запас для повільного диска.</summary>
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(1);

    private readonly ChannelOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly string _filePath;

    public UpdateMark(ChannelOptions options, TimeProvider timeProvider)
    {
        _options = options;
        _timeProvider = timeProvider;
        _filePath = Path.Combine(options.DataFolder, FileName);
    }

    public bool IsActive => IsFresh();

    public void Set()
    {
        DataFolder.Create(_options.DataFolder);
        File.WriteAllBytes(_filePath, []);
        DateTime now = _timeProvider.GetUtcNow().UtcDateTime;
        File.SetLastWriteTimeUtc(_filePath, now);
    }

    public void Clear()
    {
        // Без теки даних File.Delete кидає виняток, а прибирати там нічого.
        if (File.Exists(_filePath))
        {
            File.Delete(_filePath);
        }
    }

    private bool IsFresh()
    {
        if (File.Exists(_filePath) is false)
        {
            return false;
        }

        // Час із майбутнього (годинник перевели) не діє: інакше позначка лишилася б надовго.
        TimeSpan age = _timeProvider.GetUtcNow() - File.GetLastWriteTimeUtc(_filePath);
        return age >= TimeSpan.Zero && age < Lifetime;
    }
}
