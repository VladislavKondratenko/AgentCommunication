using System.Text.Json;
using AgentCommunication.Protocol.Channel;
using AgentCommunication.Protocol.Versions;

namespace AgentCommunication.Protocol.Updates;

internal sealed class VersionNews : IVersionNews
{
    public const string FileName = "new-version.json";

    private readonly ChannelOptions _options;
    private readonly string _filePath;

    public VersionNews(ChannelOptions options)
    {
        _options = options;
        _filePath = Path.Combine(options.DataFolder, FileName);
    }

    // Примітка не варта того, щоб через пошкоджений файл не працював хук.
    public string? FindNewVersion()
    {
        try
        {
            byte[] json = File.ReadAllBytes(_filePath);
            VersionNewsRecord? record = JsonSerializer.Deserialize<VersionNewsRecord>(json, ChannelJson.Options);
            return record?.InstalledVersion == ProgramVersion.Current ? record.NewVersion : null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }

    public async ValueTask SaveAsync(string? newVersion, CancellationToken cancellationToken)
    {
        DataFolder.Create(_options.DataFolder);
        VersionNewsRecord record = new() { InstalledVersion = ProgramVersion.Current, NewVersion = newVersion };
        byte[] json = JsonSerializer.SerializeToUtf8Bytes(record, ChannelJson.Options);
        string newFilePath = $"{_filePath}.{Environment.ProcessId}.tmp";
        await File.WriteAllBytesAsync(newFilePath, json, cancellationToken);
        File.Move(newFilePath, _filePath, overwrite: true);
    }
}
