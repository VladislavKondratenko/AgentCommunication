using AgentCommunication.Host.Features.Projects.Storage;
using AgentCommunication.Protocol.Channel;
using AgentCommunication.Telegram;
using Microsoft.Extensions.Options;

namespace AgentCommunication.Host.Features.Images.Download;

internal sealed class AttachmentFolder : IAttachmentFolder, IDisposable
{
    // Назва старша за файли (X59): інша лишила б на диску завантажене попередньою версією.
    private const string FolderName = "images";

    // X52.
    private const long MaximumTotalBytes = 100 * 1024 * 1024;

    // X52. Час останнього звернення — це час зміни файла: час читання псують антивірус і пошук.
    private static readonly TimeSpan Lifetime = TimeSpan.FromHours(1);

    private readonly string _path;
    private readonly AttachmentFiles _files;
    private readonly TimeProvider _timeProvider;
    // Семафор, а не lock: файл до 20 МБ пишеться асинхронно, і ті, хто чекає, не тримають потоків.
    private readonly SemaphoreSlim _gate = new(1, 1);

    // Завантаження, що тривають: true — повідомлення тим часом змінили, тож завантажене вже старе.
    private readonly Dictionary<AttachmentQuery, bool> _downloads = [];

    private bool _isCleared;

    public AttachmentFolder(IOptions<ProjectStoreOptions> options, TimeProvider timeProvider)
    {
        _path = Path.Combine(options.Value.DataFolder, FolderName);
        _files = new(_path);
        _timeProvider = timeProvider;
    }

    public async ValueTask<string?> AcquireFileAsync(AttachmentQuery attachment, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            _files.EnsureNotLinked();
            RemoveLeftovers();

            FileInfo? file = AttachmentExtensions.GetPossible(attachment.Kind)
                .Select(x => new FileInfo(_files.BuildPath(attachment, x)))
                .FirstOrDefault(x => x.Exists && x.LinkTarget is null && IsExpired(x) is false);
            if (file is null)
            {
                _downloads[attachment] = false;
                return null;
            }

            File.SetLastWriteTimeUtc(file.FullName, GetNow());
            return file.FullName;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async ValueTask<string?> SaveFileAsync(DownloadedAttachment attachment, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            _files.EnsureNotLinked();
            RemoveLeftovers();
            if (_downloads.Remove(attachment.Source, out bool isReplaced) && isReplaced)
            {
                return null;
            }

            DataFolder.Create(_path);

            FileInfo file = new(_files.BuildPath(attachment.Source, attachment.Extension));
            await AttachmentFiles.WriteAsync(file, attachment, cancellationToken);
            // Час файла — за тим самим годинником, за яким рахується строк життя.
            File.SetLastWriteTimeUtc(file.FullName, GetNow());
            RemoveUnneeded(file.Name);
            return file.FullName;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async ValueTask RemoveFilesAsync(long groupId, long messageId, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            RemoveLeftovers();
            AttachmentQuery[] running =
                [.. _downloads.Keys.Where(x => x.GroupId == groupId && x.MessageId == messageId)];
            foreach (AttachmentQuery attachment in running)
            {
                _downloads[attachment] = true;
            }

            foreach (FileInfo file in _files.FindMessageFiles(groupId, messageId))
            {
                RemoveReplaced(file);
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    public async ValueTask RemoveObsoleteAsync(CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            RemoveLeftovers();
            RemoveUnneeded(keptName: null);
        }
        finally
        {
            _gate.Release();
        }
    }

    public void Dispose()
    {
        _gate.Dispose();
    }

    // Канал приймає запити раніше, ніж стартують служби: стирання зі служби могло б забрати щойно відданий файл.
    private void RemoveLeftovers()
    {
        if (_isCleared)
        {
            return;
        }

        foreach (FileInfo file in _files.FindOwnFiles())
        {
            AttachmentFiles.TryDelete(file);
        }

        _isCleared = true;
    }

    // Зайнятий файл одразу стає застарілим: його вже не віддадуть, а зітре наступне очищення.
    private static void RemoveReplaced(FileInfo file)
    {
        if (AttachmentFiles.TryDelete(file) is false)
        {
            File.SetLastWriteTimeUtc(file.FullName, DateTime.UnixEpoch);
        }
    }

    private void RemoveUnneeded(string? keptName)
    {
        IReadOnlyList<FileInfo> files = _files.FindOwnFiles();
        long totalBytes = files.Sum(x => x.Length);
        foreach (FileInfo file in files.Where(x => x.Name != keptName))
        {
            long length = file.Length;
            bool isUnneeded = IsExpired(file) || totalBytes > MaximumTotalBytes;
            if (isUnneeded && AttachmentFiles.TryDelete(file))
            {
                totalBytes -= length;
            }
        }
    }

    private bool IsExpired(FileInfo file)
    {
        return GetNow() - file.LastWriteTimeUtc >= Lifetime;
    }

    private DateTime GetNow()
    {
        return _timeProvider.GetUtcNow().UtcDateTime;
    }
}
