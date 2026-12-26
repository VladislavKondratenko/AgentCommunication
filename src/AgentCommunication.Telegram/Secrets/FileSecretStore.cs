using Microsoft.Extensions.Options;

namespace AgentCommunication.Telegram.Secrets;

internal sealed class FileSecretStore : ISecretStore
{
    private const string TemporarySuffix = ".new";
    private const UnixFileMode OwnerOnlyFile = UnixFileMode.UserRead | UnixFileMode.UserWrite;
    private const UnixFileMode OwnerOnlyFolder = OwnerOnlyFile | UnixFileMode.UserExecute;

    private readonly ISecretCipher _cipher;
    private readonly string _folder;
    private readonly Lock _fileLock = new();

    public FileSecretStore(ISecretCipher cipher, IOptions<TelegramOptions> options)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(options.Value.DataFolder);
        _cipher = cipher;
        _folder = options.Value.DataFolder;
    }

    public bool HasSecret(SecretKind kind) => File.Exists(GetPath(kind));

    public byte[]? ReadSecret(SecretKind kind)
    {
        lock (_fileLock)
        {
            string path = GetPath(kind);
            return File.Exists(path) ? _cipher.Decode(File.ReadAllBytes(path)) : null;
        }
    }

    public void WriteSecret(SecretKind kind, byte[] value)
    {
        byte[] encoded = _cipher.Encode(value);
        lock (_fileLock)
        {
            CreateFolder();
            string path = GetPath(kind);
            string temporaryPath = GetTemporaryPath(path);

            try
            {
                WriteFile(temporaryPath, encoded);
                // Заміна атомарна: збій посеред запису не лишає людину без входу (A4).
                File.Move(temporaryPath, path, overwrite: true);
            }
            finally
            {
                DeleteFile(temporaryPath);
            }
        }
    }

    public void DeleteSecret(SecretKind kind)
    {
        lock (_fileLock)
        {
            string path = GetPath(kind);
            try
            {
                DeleteFile(path);
            }
            finally
            {
                // Тимчасовий файл перерваного запису — така сама сесія: після виходу її на диску бути не може.
                DeleteFile(GetTemporaryPath(path));
            }
        }
    }

    private static string GetTemporaryPath(string path) => $"{path}{TemporarySuffix}";

    private static void DeleteFile(string path)
    {
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }

    private static void WriteFile(string path, byte[] content)
    {
        // Чужий файл чи посилання на цьому місці зберегли б свої права або відвели б запис деінде.
        File.Delete(path);
        using FileStream file = CreateFile(path);
        file.Write(content);
        file.Flush(flushToDisk: true);
    }

    private static FileStream CreateFile(string path)
    {
        FileStreamOptions options = new()
        {
            Mode = FileMode.CreateNew,
            Access = FileAccess.Write,
            Share = FileShare.None,
        };
        if (OperatingSystem.IsWindows())
        {
            return new(path, options);
        }

        options.UnixCreateMode = OwnerOnlyFile;
        return new(path, options);
    }

    private void CreateFolder()
    {
        if (OperatingSystem.IsWindows())
        {
            Directory.CreateDirectory(_folder);
        }
        else
        {
            Directory.CreateDirectory(_folder, OwnerOnlyFolder);
        }
    }

    private string GetPath(SecretKind kind)
    {
        string name = kind switch
        {
            SecretKind.ApiKey => "telegram-key.bin",
            SecretKind.Session => "telegram-session.bin",
            _ => throw new ArgumentOutOfRangeException(nameof(kind)),
        };
        return Path.Combine(_folder, name);
    }
}
