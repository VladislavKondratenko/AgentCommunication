using System.Runtime.Versioning;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Images.Download;
using AgentCommunication.Host.Features.Images.Formats;
using AgentCommunication.Host.Features.Projects.Storage;
using AgentCommunication.Host.Tests.Features.Projects.Mocks;
using AgentCommunication.Telegram;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Images.Download;

public sealed class AttachmentFolderTests : IDisposable
{
    private const long GroupId = -100;
    private const string FolderName = "images";
    private const string ForeignName = "notes.png";
    private const int LargeLength = 20 * 1024 * 1024;

    private static readonly DateTimeOffset Start = new(2026, 12, 26, 10, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan Lifetime = TimeSpan.FromHours(1);
    private static readonly TimeSpan Step = TimeSpan.FromMinutes(1);

    private readonly TemporaryFolder _data = new();
    private readonly FakeTimeProvider _time = new(Start);
    private readonly AttachmentFolder _folder;

    public AttachmentFolderTests()
    {
        _folder = OpenFolder();
    }

    [Fact(DisplayName = "Файл стирається за годину після останнього звернення, а не після завантаження")]
    public async Task RemoveObsolete_WhenFilesAreOld()
    {
        string forgotten = await SaveFileAsync(1, 1);
        string used = await SaveFileAsync(2, 1);
        _time.Advance(Step);
        await _folder.AcquireFileAsync(BuildQuery(2), CancellationToken.None);
        _time.Advance(Lifetime - Step);

        await _folder.RemoveObsoleteAsync(CancellationToken.None);

        Assert.False(File.Exists(forgotten));
        Assert.True(File.Exists(used));
    }

    [Fact(DisplayName = "Понад 100 МБ стирається найдавніший за зверненням, а щойно завантажений лишається")]
    public async Task SaveFile_WhenFolderIsFull()
    {
        const int fullCount = 5;
        List<string> paths = [];
        for (int messageId = 1; messageId <= fullCount; messageId++)
        {
            string path = await SaveFileAsync(messageId, LargeLength);
            paths.Add(path);
            _time.Advance(Step);
        }

        await _folder.AcquireFileAsync(BuildQuery(1), CancellationToken.None);
        bool wasFull = paths.All(File.Exists);
        string added = await SaveFileAsync(fullCount + 1, 1);

        IEnumerable<string> removed = paths.Where(x => File.Exists(x) is false);
        Assert.True(wasFull);
        Assert.Equal([paths[1]], removed);
        Assert.True(File.Exists(added));
    }

    [Fact(DisplayName = "Новий процес стирає зображення попереднього разом із недописаними, а чужих файлів не чіпає")]
    public async Task RemoveObsolete_WhenProcessRestarts()
    {
        string image = await SaveFileAsync(1, 1);
        string partial = WriteFile("-100_2.png.tmp");
        string file = WriteFile("-100_3.file");
        string foreign = WriteFile(ForeignName);
        string similar = WriteFile("-100_1.png.bak");
        using AttachmentFolder restarted = OpenFolder();

        await restarted.RemoveObsoleteAsync(CancellationToken.None);

        Assert.False(File.Exists(image));
        Assert.False(File.Exists(partial));
        Assert.False(File.Exists(file));
        Assert.True(File.Exists(foreign));
        Assert.True(File.Exists(similar));
    }

    [Fact(DisplayName = "Запит, що випередив службу очищення, свого файла не втрачає")]
    public async Task RemoveObsolete_WhenFileIsSavedBeforeIt()
    {
        string image = await SaveFileAsync(1, 1);

        await _folder.RemoveObsoleteAsync(CancellationToken.None);

        Assert.True(File.Exists(image));
    }

    [Fact(DisplayName = "Зайнятий файл не заважає стерти решту, а сам зникає наступного разу")]
    public async Task RemoveObsolete_WhenFileIsBusy()
    {
        string busy = await SaveFileAsync(1, 1);
        string free = await SaveFileAsync(2, 1);
        _time.Advance(Lifetime);
        using (FileStream stream = new(busy, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            await _folder.RemoveObsoleteAsync(CancellationToken.None);
        }

        bool isFreeRemoved = File.Exists(free) is false;
        await _folder.RemoveObsoleteAsync(CancellationToken.None);

        Assert.True(isFreeRemoved);
        Assert.False(File.Exists(busy));
    }

    [UnixFact(DisplayName = "Завантажене читає лише власник: у файлі може бути секрет (X59)")]
    [UnsupportedOSPlatform("windows")]
    public async Task SaveFile_WhenOnUnix()
    {
        const UnixFileMode expected = UnixFileMode.UserRead | UnixFileMode.UserWrite;

        string path = await SaveFileAsync(1, 1);

        Assert.Equal(expected, File.GetUnixFileMode(path));
    }

    [Fact(DisplayName = "Усе завантажене зі зміненого повідомлення стирається, сусіднє лишається")]
    public async Task RemoveFile_WhenMessageChanged()
    {
        const long similarId = 11;
        string replaced = await SaveFileAsync(1, 1);
        string similar = await SaveFileAsync(similarId, 1);
        string file = WriteFile("-100_1.file");

        await _folder.RemoveFilesAsync(GroupId, 1, CancellationToken.None);

        Assert.False(File.Exists(replaced));
        Assert.False(File.Exists(file));
        Assert.True(File.Exists(similar));
    }

    [Fact(DisplayName = "Зайнятий файл зміненого повідомлення більше не віддається, а стирає його наступне очищення")]
    public async Task RemoveFile_WhenFileIsBusy()
    {
        string busy = await SaveFileAsync(1, 1);
        AttachmentQuery image = BuildQuery(1);
        using (FileStream stream = new(busy, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            await _folder.RemoveFilesAsync(GroupId, 1, CancellationToken.None);
        }

        string? found = await _folder.AcquireFileAsync(image, CancellationToken.None);
        await _folder.RemoveObsoleteAsync(CancellationToken.None);

        Assert.Null(found);
        Assert.False(File.Exists(busy));
    }

    [Fact(DisplayName = "Повідомлення змінили під час завантаження: старий вміст не записується, а новий — так")]
    public async Task SaveFile_WhenMessageChangedMeanwhile()
    {
        AttachmentQuery image = BuildQuery(1);
        DownloadedAttachment downloaded = BuildImage(1, 1);
        await _folder.AcquireFileAsync(image, CancellationToken.None);
        await _folder.RemoveFilesAsync(GroupId, 1, CancellationToken.None);

        string? outdated = await _folder.SaveFileAsync(downloaded, CancellationToken.None);
        await _folder.AcquireFileAsync(image, CancellationToken.None);
        string? current = await _folder.SaveFileAsync(downloaded, CancellationToken.None);

        Assert.Null(outdated);
        Assert.True(File.Exists(current));
    }

    [Fact(DisplayName = "Перерваний запис не дає недописаного файла, а наступна спроба вдається")]
    public async Task SaveFile_WhenCancelled()
    {
        AttachmentQuery image = BuildQuery(1);
        DownloadedAttachment downloaded = BuildImage(1, LargeLength);
        using CancellationTokenSource cancelled = new();
        await cancelled.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => _folder.SaveFileAsync(downloaded, cancelled.Token).AsTask());
        string? partial = await _folder.AcquireFileAsync(image, CancellationToken.None);
        string saved = await SaveFileAsync(1, LargeLength);

        Assert.Null(partial);
        FileInfo file = new(saved);
        Assert.Equal(LargeLength, file.Length);
    }

    [Fact(DisplayName = "Тека, що є посиланням: файлів за ним не стирають і нових туди не пишуть")]
    public async Task Folder_WhenItIsLink()
    {
        const string outside = "outside";
        string file = _data.WriteFile(Path.Combine(outside, "-100_1.png"), "x");
        string target = Path.Combine(_data.Path, outside);
        string link = Path.Combine(_data.Path, FolderName);
        await FolderLink.CreateAsync(link, target);

        await _folder.RemoveObsoleteAsync(CancellationToken.None);
        DomainException exception = await Assert.ThrowsAsync<DomainException>(() => SaveFileAsync(2, 1));
        bool isKept = File.Exists(file);
        Directory.Delete(link);

        Assert.True(isKept);
        Assert.Equal(ErrorCode.InvalidInput, exception.Code);
    }

    public void Dispose()
    {
        _folder.Dispose();
        _data.Dispose();
    }

    private static AttachmentQuery BuildQuery(long messageId)
    {
        return new() { GroupId = GroupId, MessageId = messageId, Kind = AttachmentKind.Image };
    }

    private static DownloadedAttachment BuildImage(long messageId, int length)
    {
        byte[] content = new byte[length];
        return new() { Source = BuildQuery(messageId), Extension = ImageFormats.PngExtension, Content = content };
    }

    private AttachmentFolder OpenFolder()
    {
        ProjectStoreOptions options = new() { DataFolder = _data.Path };
        return new(Options.Create(options), _time);
    }

    private string WriteFile(string name)
    {
        string relativePath = Path.Combine(FolderName, name);
        return _data.WriteFile(relativePath, "x");
    }

    private async Task<string> SaveFileAsync(long messageId, int length)
    {
        DownloadedAttachment image = BuildImage(messageId, length);
        string? path = await _folder.SaveFileAsync(image, CancellationToken.None);
        Assert.NotNull(path);
        return path;
    }
}
