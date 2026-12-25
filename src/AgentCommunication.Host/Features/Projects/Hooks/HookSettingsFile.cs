using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Host.Resources;

namespace AgentCommunication.Host.Features.Projects.Hooks;

internal sealed class HookSettingsFile : IHookSettingsFile
{
    public const string RelativePath = ".claude/settings.local.json";
    public const string TemporaryRelativePath = $"{RelativePath}{TemporarySuffix}";

    private const string FolderName = ".claude";
    private const string TemporarySuffix = ".agentcomm.tmp";
    private const string HooksKey = "hooks";
    private const int MaximumAttempts = 5;

    private static readonly JsonDocumentOptions ReadOptions = new() { AllowDuplicateProperties = false };

    private static readonly JsonSerializerOptions WriteOptions = new()
    {
        WriteIndented = true,
        NewLine = "\n",
        // Файл читає людина: без цього кирилиця стала б кодами.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public bool IsLinked(string root)
    {
        string folderPath = Path.Combine(root, FolderName);
        string filePath = Path.Combine(root, RelativePath);
        DirectoryInfo folder = new(folderPath);
        FileInfo file = new(filePath);
        return folder.LinkTarget is not null || file.LinkTarget is not null;
    }

    public async ValueTask<JsonObject?> LoadAsync(string root, CancellationToken cancellationToken)
    {
        string? json = await ReadTextAsync(root, cancellationToken);
        return json is null ? null : ParseSettings(root, json);
    }

    public async ValueTask UpdateAsync(string root, Action<JsonObject> change, CancellationToken cancellationToken)
    {
        for (int attempt = 0; attempt < MaximumAttempts; attempt++)
        {
            if (await TryUpdateAsync(root, change, cancellationToken))
            {
                return;
            }
        }

        string message = Texts.Format(Texts.HookSettingsBusy, RelativePath);
        throw new DomainException(ErrorCode.InvalidInput, message);
    }

    private async ValueTask<bool> TryUpdateAsync(string root, Action<JsonObject> change, CancellationToken cancellationToken)
    {
        string? json = await ReadTextAsync(root, cancellationToken);
        JsonObject settings = json is null ? [] : ParseSettings(root, json);
        string? changedJson = FindChangedText(settings, change);
        if (changedJson is null)
        {
            return true;
        }

        string temporaryPath = Path.Combine(root, TemporaryRelativePath);
        try
        {
            await WriteTemporaryAsync(root, changedJson, cancellationToken);

            // Claude Code міг щойно дописати дозвіл людини: заміна стерла б його.
            string? currentJson = await ReadTextAsync(root, cancellationToken);
            if (currentJson != json)
            {
                return false;
            }

            File.Move(temporaryPath, Path.Combine(root, RelativePath), overwrite: true);
            return true;
        }
        finally
        {
            File.Delete(temporaryPath);
        }
    }

    // Null — зміна нічого не змінила.
    private static string? FindChangedText(JsonObject settings, Action<JsonObject> change)
    {
        JsonNode original = settings.DeepClone();
        change(settings);
        return JsonNode.DeepEquals(original, settings) ? null : $"{settings.ToJsonString(WriteOptions)}\n";
    }

    private static async ValueTask WriteTemporaryAsync(string root, string json, CancellationToken cancellationToken)
    {
        string path = Path.Combine(root, RelativePath);
        string temporaryPath = Path.Combine(root, TemporaryRelativePath);
        Directory.CreateDirectory(Path.Combine(root, FolderName));
        // Видалити й створити наново: у репозиторії під цією назвою могло б лежати посилання назовні.
        File.Delete(temporaryPath);

        FileStreamOptions options = BuildTemporaryOptions(path);
        await using FileStream stream = new(temporaryPath, options);
        CopyUnixMode(path, stream);
        byte[] content = Encoding.UTF8.GetBytes(json);
        await stream.WriteAsync(content, cancellationToken);
        stream.Flush(flushToDisk: true);
    }

    // У файлі бувають секрети (env), тож заміна не повинна відкрити його іншим користувачам.
    private static FileStreamOptions BuildTemporaryOptions(string path)
    {
        FileStreamOptions options = new()
        {
            Mode = FileMode.CreateNew,
            Access = FileAccess.Write,
            Share = FileShare.None,
            Options = FileOptions.Asynchronous,
        };
        if (OperatingSystem.IsWindows() || File.Exists(path) is false)
        {
            return options;
        }

        options.UnixCreateMode = File.GetUnixFileMode(path);
        return options;
    }

    // umask міг забрати частину прав під час створення.
    private static void CopyUnixMode(string path, FileStream stream)
    {
        if (OperatingSystem.IsWindows() || File.Exists(path) is false)
        {
            return;
        }

        UnixFileMode mode = File.GetUnixFileMode(path);
        File.SetUnixFileMode(stream.SafeFileHandle, mode);
    }

    private async ValueTask<string?> ReadTextAsync(string root, CancellationToken cancellationToken)
    {
        EnsureNotLinked(root);
        string path = Path.Combine(root, RelativePath);
        return File.Exists(path) ? await File.ReadAllTextAsync(path, cancellationToken) : null;
    }

    private void EnsureNotLinked(string root)
    {
        if (IsLinked(root))
        {
            string message = Texts.Format(Texts.HookSettingsLinked, RelativePath);
            throw new DomainException(ErrorCode.InvalidInput, message);
        }
    }

    private static JsonObject ParseSettings(string root, string json)
    {
        string path = Path.Combine(root, RelativePath);
        string message = Texts.Format(Texts.HookSettingsBroken, path);
        return FindSettings(json) ?? throw new DomainException(ErrorCode.InvalidInput, message);
    }

    private static JsonObject? FindSettings(string json)
    {
        try
        {
            JsonNode? node = JsonNode.Parse(json, nodeOptions: null, ReadOptions);
            return node is JsonObject settings && HasKnownShape(settings) ? settings : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static bool HasKnownShape(JsonObject settings)
    {
        return settings[HooksKey] switch
        {
            null => settings.ContainsKey(HooksKey) is false,
            JsonObject hooks => hooks.All(x => x.Value is JsonArray),
            _ => false,
        };
    }
}
