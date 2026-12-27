using AgentCommunication.Domain.Errors;
using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Images.Download;
using AgentCommunication.Host.Resources;
using AgentCommunication.Host.Tests.Features.Claims.Mocks;
using AgentCommunication.Host.Tests.Features.Images.Mocks;
using AgentCommunication.Protocol.Agents;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Images.Download;

public sealed class AttachmentDownloaderTests : IDisposable
{
    private const string Chat = "chat-1";
    private const long MessageId = 7;

    private readonly HostSandbox _sandbox = new();
    private readonly CancellationToken _token = CancellationToken.None;

    [Fact(DisplayName = "Файл названо за групою, повідомленням і справжнім форматом; лежить у теці images")]
    public async Task Download_WhenImageIsNew()
    {
        byte[] content = ImageExample.BuildWebp();
        string name = $"{FakeGroup.GroupId}_{MessageId}.webp";
        string expected = Path.Combine(_sandbox.DataFolder, "images", name);
        _sandbox.Group.AttachmentContent = content;

        string path = await FetchAsync(MessageId);

        byte[] saved = await File.ReadAllBytesAsync(path, _token);
        string folder = Path.GetDirectoryName(expected) ?? expected;
        string[] files = Directory.GetFiles(folder);
        Assert.Equal(expected, path);
        Assert.Equal(content, saved);
        Assert.Equal([expected], files);
    }

    [Fact(DisplayName = "Файл названо лише за групою й повідомленням; вміст будь-який і записаний без змін (X59)")]
    public async Task DownloadFile_WhenFileIsNew()
    {
        byte[] content = [.. "KEY=local"u8];
        string expected = Path.Combine(_sandbox.DataFolder, "images", $"{FakeGroup.GroupId}_{MessageId}.file");
        _sandbox.Group.AttachmentContent = content;

        DownloadedFile file = await FetchFileAsync();
        DownloadedFile repeated = await FetchFileAsync();

        byte[] saved = await File.ReadAllBytesAsync(file.Path, _token);
        Assert.Equal(expected, file.Path);
        Assert.Null(file.EditedAt);
        Assert.Equal(file, repeated);
        Assert.Equal(content, saved);
        Assert.Equal(AttachmentKind.File, _sandbox.Group.LastDownloadKind);
        Assert.Equal(1, _sandbox.Group.DownloadCount);
    }

    [Fact(DisplayName = "Час зміни — той, з якого взято вміст: готовий файл несе його й далі, а стертий замінено разом із часом")]
    public async Task DownloadFile_WhenMessageIsEdited()
    {
        DateTimeOffset firstEdit = _sandbox.Clock.GetUtcNow();
        DateTimeOffset secondEdit = firstEdit.AddMinutes(1);
        _sandbox.Group.AttachmentEditedAt = firstEdit;
        DownloadedFile first = await FetchFileAsync();
        _sandbox.Group.AttachmentEditedAt = secondEdit;

        DownloadedFile cached = await FetchFileAsync();
        await _sandbox.GetService<IAttachmentFolder>().RemoveFilesAsync(FakeGroup.GroupId, MessageId, _token);
        DownloadedFile renewed = await FetchFileAsync();

        Assert.Equal(firstEdit, first.EditedAt);
        Assert.Equal(firstEdit, cached.EditedAt);
        Assert.Equal(secondEdit, renewed.EditedAt);
    }

    [Fact(DisplayName = "Завантажений файл не віддається як зображення: про вид знову питають Telegram")]
    public async Task DownloadImage_WhenFileIsSaved()
    {
        const int expectedCount = 2;
        _sandbox.Group.AttachmentContent = [.. "KEY=local"u8];
        await FetchFileAsync();

        DomainException exception = await Assert.ThrowsAsync<DomainException>(() => FetchAsync(MessageId).AsTask());

        Assert.Equal(ErrorCode.InvalidInput, exception.Code);
        Assert.Equal(AttachmentKind.Image, _sandbox.Group.LastDownloadKind);
        Assert.Equal(expectedCount, _sandbox.Group.DownloadCount);
    }

    [Fact(DisplayName = "Повторний запит бере готовий файл, а за годину без звернень завантажує знову")]
    public async Task Download_WhenRepeated()
    {
        const int expectedCount = 2;
        TimeSpan recent = TimeSpan.FromMinutes(59);
        TimeSpan lifetime = TimeSpan.FromHours(1);
        _sandbox.Group.AttachmentContent = ImageExample.BuildWebp();
        string first = await FetchAsync(MessageId);

        _sandbox.AdvanceTime(recent);
        string second = await FetchAsync(MessageId);
        _sandbox.AdvanceTime(recent);
        string third = await FetchAsync(MessageId);
        int freshCount = _sandbox.Group.DownloadCount;
        _sandbox.AdvanceTime(lifetime);
        await FetchAsync(MessageId);

        Assert.Equal(first, second);
        Assert.Equal(first, third);
        Assert.Equal(1, freshCount);
        Assert.Equal(expectedCount, _sandbox.Group.DownloadCount);
    }

    [Fact(DisplayName = "Два одночасні запити того самого — одне завантаження")]
    public async Task Download_WhenRequestsAreConcurrent()
    {
        TaskCompletionSource gate = new();
        _sandbox.Group.AttachmentContent = ImageExample.BuildWebp();
        _sandbox.Group.DownloadGate = gate.Task;
        Task<string> first = FetchAsync(MessageId).AsTask();
        Task<string> second = FetchAsync(MessageId).AsTask();

        gate.SetResult();
        string[] paths = await Task.WhenAll(first, second);

        Assert.Equal(paths[0], paths[1]);
        Assert.Equal(1, _sandbox.Group.DownloadCount);
    }

    [Fact(DisplayName = "Вміст, що не є зображенням, на диск не потрапляє")]
    public async Task Download_WhenContentIsOther()
    {
        _sandbox.Group.AttachmentContent = [.. "#!/bin/sh"u8];

        DomainException exception = await Assert.ThrowsAsync<DomainException>(() => FetchAsync(MessageId).AsTask());

        string folder = Path.Combine(_sandbox.DataFolder, "images");
        Assert.Equal(ErrorCode.InvalidInput, exception.Code);
        Assert.Equal(Texts.Images_NotImage, exception.Message);
        Assert.False(Directory.Exists(folder));
    }

    public void Dispose()
    {
        _sandbox.Dispose();
    }

    private ValueTask<DownloadedFile> FetchFileAsync()
    {
        AttachmentRequest request = new() { Session = HostSandbox.BuildSession(Chat), MessageId = MessageId };
        return _sandbox.Agents.DownloadFileAsync(request, _token);
    }

    private ValueTask<string> FetchAsync(long messageId)
    {
        AttachmentRequest request = new() { Session = HostSandbox.BuildSession(Chat), MessageId = messageId };
        return _sandbox.Agents.DownloadImageAsync(request, _token);
    }
}
