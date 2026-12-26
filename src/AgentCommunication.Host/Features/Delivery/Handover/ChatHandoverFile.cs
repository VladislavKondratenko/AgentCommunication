using AgentCommunication.Host.Features.Projects.Storage;
using Microsoft.Extensions.Options;

namespace AgentCommunication.Host.Features.Delivery.Handover;

internal sealed class ChatHandoverFile : IChatHandoverFile
{
    private const string FileName = "chats.bin";
    private const string TemporarySuffix = ".new";
    private const UnixFileMode OwnerOnly = UnixFileMode.UserRead | UnixFileMode.UserWrite;
    private const int SingleUser = 1;
    private const int MaximumDeleteCount = 5;

    // Антивірус чи індексатор тримає щойно записаний файл частки секунди.
    private static readonly TimeSpan DeletePause = TimeSpan.FromMilliseconds(100);

    private readonly string _path;
    private readonly string _temporaryPath;
    private readonly TimeProvider _timeProvider;
    // Повторна зупинка може прийти, доки перша ще пише: вони не повинні ділити тимчасовий файл.
    private readonly SemaphoreSlim _fileGate = new(SingleUser, SingleUser);

    public ChatHandoverFile(IOptions<ProjectStoreOptions> options, TimeProvider timeProvider)
    {
        _path = Path.Combine(options.Value.DataFolder, FileName);
        _temporaryPath = $"{_path}{TemporarySuffix}";
        _timeProvider = timeProvider;
    }

    public async ValueTask WriteAsync(byte[] encoded, CancellationToken cancellationToken)
    {
        await _fileGate.WaitAsync(cancellationToken);
        try
        {
            await WriteCoreAsync(encoded, cancellationToken);
        }
        finally
        {
            _fileGate.Release();
        }
    }

    public async ValueTask<byte[]?> ReadOnceAsync(CancellationToken cancellationToken)
    {
        await _fileGate.WaitAsync(cancellationToken);
        try
        {
            return await ReadCoreAsync(cancellationToken);
        }
        finally
        {
            _fileGate.Release();
        }
    }

    public async ValueTask DeleteAsync(CancellationToken cancellationToken)
    {
        await _fileGate.WaitAsync(cancellationToken);
        try
        {
            await DeleteFilesAsync(cancellationToken);
        }
        finally
        {
            _fileGate.Release();
        }
    }

    private async ValueTask WriteCoreAsync(byte[] encoded, CancellationToken cancellationToken)
    {
        try
        {
            await WriteTemporaryFileAsync(encoded, cancellationToken);
            File.Move(_temporaryPath, _path, overwrite: true);
        }
        finally
        {
            await DeleteFileAsync(_temporaryPath, CancellationToken.None);
        }
    }

    private async ValueTask<byte[]?> ReadCoreAsync(CancellationToken cancellationToken)
    {
        try
        {
            // Сам відкриває файл із FileOptions.Asynchronous.
            return File.Exists(_path) ? await File.ReadAllBytesAsync(_path, cancellationToken) : null;
        }
        finally
        {
            await DeleteFilesAsync(CancellationToken.None);
        }
    }

    private async ValueTask DeleteFilesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await DeleteFileAsync(_path, cancellationToken);
        }
        finally
        {
            await DeleteFileAsync(_temporaryPath, cancellationToken);
        }
    }

    private async ValueTask DeleteFileAsync(string path, CancellationToken cancellationToken)
    {
        for (int attempt = 1; attempt < MaximumDeleteCount; attempt++)
        {
            if (TryDelete(path))
            {
                return;
            }

            await Task.Delay(DeletePause, _timeProvider, cancellationToken);
        }

        // Остання спроба: її виняток каже, що вміст лишився на диску.
        File.Delete(path);
    }

    private static bool TryDelete(string path)
    {
        try
        {
            File.Delete(path);
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private async ValueTask WriteTemporaryFileAsync(byte[] encoded, CancellationToken cancellationToken)
    {
        // Чужий файл чи посилання на цьому місці зберегли б свої права або відвели б запис деінде.
        await DeleteFileAsync(_temporaryPath, cancellationToken);
        await using FileStream file = CreateTemporaryFile();
        await file.WriteAsync(encoded, cancellationToken);
        // Без цього після збою живлення заміна могла б указувати на ще не записаний вміст. Асинхронного варіанта немає.
        file.Flush(flushToDisk: true);
    }

    private FileStream CreateTemporaryFile()
    {
        FileStreamOptions options = new()
        {
            Mode = FileMode.CreateNew,
            Access = FileAccess.Write,
            Share = FileShare.None,
            Options = FileOptions.Asynchronous,
        };
        if (OperatingSystem.IsWindows())
        {
            return new(_temporaryPath, options);
        }

        options.UnixCreateMode = OwnerOnly;
        return new(_temporaryPath, options);
    }
}
