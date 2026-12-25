using System.Text.Json;
using AgentCommunication.Protocol.Channel;

namespace AgentCommunication.Desktop.Features.Shared.Themes;

internal sealed class ThemePreference : IThemePreference
{
    private const string FileName = "theme.json";

    private readonly ThemePreferenceOptions _options;
    private readonly string _filePath;

    public ThemePreference(ThemePreferenceOptions options)
    {
        _options = options;
        _filePath = Path.Combine(options.DataFolder, FileName);
    }

    public ThemeChoice Choice => ReadChoice();

    public async ValueTask UpdateAsync(ThemeChoice choice, CancellationToken cancellationToken)
    {
        if (IsSupported(choice) is false)
        {
            throw new ArgumentOutOfRangeException(nameof(choice), choice, "Такої теми немає.");
        }

        DataFolder.Create(_options.DataFolder);
        ThemeSettings settings = new() { Choice = choice };
        byte[] json = JsonSerializer.SerializeToUtf8Bytes(settings);
        string newFilePath = $"{_filePath}.{Environment.ProcessId}.tmp";
        await File.WriteAllBytesAsync(newFilePath, json, cancellationToken);
        File.Move(newFilePath, _filePath, overwrite: true);
    }

    private static bool IsSupported(ThemeChoice choice)
    {
        return choice is ThemeChoice.System or ThemeChoice.Light or ThemeChoice.Dark;
    }

    // Тема не варта того, щоб через пошкоджений файл не відкрилося вікно: тоді діє тема системи.
    private ThemeChoice ReadChoice()
    {
        try
        {
            byte[] json = File.ReadAllBytes(_filePath);
            ThemeSettings? settings = JsonSerializer.Deserialize<ThemeSettings>(json);
            return settings is not null && IsSupported(settings.Choice) ? settings.Choice : ThemeChoice.System;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            return ThemeChoice.System;
        }
    }
}
