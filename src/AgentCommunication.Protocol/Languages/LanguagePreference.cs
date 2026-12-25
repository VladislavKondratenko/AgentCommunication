using System.Globalization;
using System.Text.Json;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Protocol.Channel;
using AgentCommunication.Protocol.Resources;

namespace AgentCommunication.Protocol.Languages;

internal sealed class LanguagePreference : ILanguagePreference
{
    private const string FileName = "language.json";

    private readonly ChannelOptions _options;
    private readonly string _filePath;
    // Програма сама змінює CurrentUICulture за вибором людини, тож мову системи треба запам'ятати до того.
    private readonly CultureInfo _systemCulture = CultureInfo.CurrentUICulture;

    public LanguagePreference(ChannelOptions options)
    {
        _options = options;
        _filePath = Path.Combine(options.DataFolder, FileName);
    }

    // Файл читається щоразу: вибір міг змінити інший процес.
    public LanguageChoice Choice => ReadChoice();

    public CultureInfo Culture => Choice switch
    {
        LanguageChoice.Ukrainian => LanguageCultures.Ukrainian,
        LanguageChoice.English => LanguageCultures.English,
        _ => LanguageCultures.FindSupported(_systemCulture),
    };

    public async ValueTask UpdateAsync(LanguageChoice choice, CancellationToken cancellationToken)
    {
        if (choice is not (LanguageChoice.System or LanguageChoice.Ukrainian or LanguageChoice.English))
        {
            throw new DomainException(ErrorCode.InvalidInput, Texts.LanguageNotSupported);
        }

        DataFolder.Create(_options.DataFolder);
        LanguageSettings settings = new() { Choice = choice };
        byte[] json = JsonSerializer.SerializeToUtf8Bytes(settings, ChannelJson.Options);
        string newFilePath = $"{_filePath}.{Environment.ProcessId}.tmp";
        await File.WriteAllBytesAsync(newFilePath, json, cancellationToken);
        File.Move(newFilePath, _filePath, overwrite: true);
    }

    // Мова не варта того, щоб через пошкоджений файл не працювала вся утиліта: тоді діє мова системи.
    private LanguageChoice ReadChoice()
    {
        try
        {
            byte[] json = File.ReadAllBytes(_filePath);
            LanguageSettings? settings = JsonSerializer.Deserialize<LanguageSettings>(json, ChannelJson.Options);
            return settings is null or { Choice: LanguageChoice.None } ? LanguageChoice.System : settings.Choice;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            return LanguageChoice.System;
        }
    }
}
