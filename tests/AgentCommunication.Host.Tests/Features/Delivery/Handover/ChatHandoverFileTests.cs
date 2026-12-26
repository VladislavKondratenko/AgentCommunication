using System.Runtime.Versioning;
using AgentCommunication.Host.Features.Delivery.Handover;
using AgentCommunication.Host.Features.Projects.Storage;
using AgentCommunication.Host.Tests.Features.Projects.Mocks;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Delivery.Handover;

public sealed class ChatHandoverFileTests : IDisposable
{
    private static readonly byte[] Content = [1, 2, 3];
    private static readonly TimeSpan Pause = TimeSpan.FromMilliseconds(100);

    private readonly CancellationToken _token = CancellationToken.None;
    private readonly TemporaryFolder _folder = new();
    private readonly FakeTimeProvider _time = new();
    private readonly ChatHandoverFile _file;
    private readonly string _path;
    private readonly string _temporaryPath;

    public ChatHandoverFileTests()
    {
        ProjectStoreOptions options = new() { DataFolder = _folder.Path };
        _file = new(Options.Create(options), _time);
        _path = Path.Combine(_folder.Path, "chats.bin");
        _temporaryPath = $"{_path}.new";
    }

    [Fact(DisplayName = "Вміст читається один раз, після цього в теці нічого не лишається")]
    public async Task ReadOnce_WhenFileExists()
    {
        await _file.WriteAsync(Content, _token);

        byte[]? first = await _file.ReadOnceAsync(_token);
        byte[]? second = await _file.ReadOnceAsync(_token);

        Assert.Equal(Content, first);
        Assert.Null(second);
        Assert.Empty(Directory.GetFiles(_folder.Path));
    }

    [Fact(DisplayName = "Залишок перерваного запису зникає на старті, навіть коли самого файла немає")]
    public async Task ReadOnce_WhenTemporaryFileIsLeft()
    {
        File.WriteAllBytes(_temporaryPath, Content);

        byte[]? content = await _file.ReadOnceAsync(_token);

        Assert.Null(content);
        Assert.Empty(Directory.GetFiles(_folder.Path));
    }

    [WindowsFact(DisplayName = "Файл не стерти: вміст не віддано")]
    public async Task ReadOnce_WhenDeletionFails()
    {
        await _file.WriteAsync(Content, _token);
        using FileStream holder = new(_path, FileMode.Open, FileAccess.Read, FileShare.Read);

        Task reading = _file.ReadOnceAsync(_token).AsTask();
        await AdvanceUntilCompletedAsync(reading);

        await Assert.ThrowsAnyAsync<IOException>(() => reading);
    }

    [WindowsFact(DisplayName = "Файл тримали лише мить: повторна спроба стерла його, вміст віддано")]
    public async Task ReadOnce_WhenDeletionFailsOnce()
    {
        await _file.WriteAsync(Content, _token);
        FileStream holder = new(_path, FileMode.Open, FileAccess.Read, FileShare.Read);

        Task<byte[]?> reading = _file.ReadOnceAsync(_token).AsTask();
        await holder.DisposeAsync();
        await AdvanceUntilCompletedAsync(reading);

        byte[]? content = await reading;
        Assert.Equal(Content, content);
        Assert.Empty(Directory.GetFiles(_folder.Path));
    }

    [Fact(DisplayName = "Стирання прибирає і файл, і залишок перерваного запису")]
    public async Task Delete_WhenBothFilesExist()
    {
        await _file.WriteAsync(Content, _token);
        File.WriteAllBytes(_temporaryPath, Content);

        await _file.DeleteAsync(_token);

        Assert.Empty(Directory.GetFiles(_folder.Path));
    }

    [Fact(DisplayName = "Залишок перерваного запису не заважає новому")]
    public async Task Write_WhenTemporaryFileIsLeft()
    {
        byte[] longerContent = [9, 9, 9, 9, 9];
        File.WriteAllBytes(_temporaryPath, longerContent);

        await _file.WriteAsync(Content, _token);

        string path = Assert.Single(Directory.GetFiles(_folder.Path));
        Assert.Equal(Content, File.ReadAllBytes(path));
    }

    [Fact(DisplayName = "Повторний запис замінює файл і не лишає тимчасових")]
    public async Task Write_WhenRepeated()
    {
        byte[] newContent = [4, 5];
        await _file.WriteAsync(Content, _token);

        await _file.WriteAsync(newContent, _token);

        string path = Assert.Single(Directory.GetFiles(_folder.Path));
        Assert.Equal(_path, path);
        Assert.Equal(newContent, File.ReadAllBytes(path));
    }

    [Fact(DisplayName = "Заміна не вдалася: тимчасовий файл прибрано")]
    public async Task Write_WhenReplacingFails()
    {
        Directory.CreateDirectory(_path);

        await Assert.ThrowsAnyAsync<Exception>(() => _file.WriteAsync(Content, _token).AsTask());

        Assert.Empty(Directory.GetFiles(_folder.Path));
    }

    [UnixFact(DisplayName = "Файл бачить лише власник")]
    [UnsupportedOSPlatform("windows")]
    public async Task Write_WhenUnix()
    {
        const UnixFileMode expected = UnixFileMode.UserRead | UnixFileMode.UserWrite;

        await _file.WriteAsync(Content, _token);

        Assert.Equal(expected, File.GetUnixFileMode(_path));
    }

    public void Dispose()
    {
        _folder.Dispose();
    }

    private async ValueTask AdvanceUntilCompletedAsync(Task work)
    {
        while (work.IsCompleted is false)
        {
            _time.Advance(Pause);
            await Task.Yield();
        }
    }
}
