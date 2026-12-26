using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Delivery.Inbox;
using AgentCommunication.Host.Features.Delivery.Sync;
using AgentCommunication.Host.Features.Images.Download;
using AgentCommunication.Host.Tests.Features.Claims.Mocks;
using AgentCommunication.Host.Tests.Features.Images.Mocks;
using AgentCommunication.Protocol.Agents;
using AgentCommunication.Telegram;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Delivery;

public sealed class ChangedImageTests : IAsyncLifetime
{
    private const string Chat = "chat";

    private static readonly TimeSpan EditDelay = TimeSpan.FromMinutes(1);

    private readonly HostSandbox _sandbox = new();
    private readonly CancellationToken _token = CancellationToken.None;

    public async Task InitializeAsync()
    {
        _sandbox.Group.ImageContent = ImageExample.BuildWebp();
        await _sandbox.ReadMissedAsync(_token);
    }

    public Task DisposeAsync()
    {
        _sandbox.Dispose();
        return Task.CompletedTask;
    }

    [Theory(DisplayName = "Повідомлення змінили чи видалили: його файл стерто, файл сусіднього лишився")]
    [InlineData(GroupEventKind.Edited)]
    [InlineData(GroupEventKind.Deleted)]
    public async Task Accept_WhenImageChanged(GroupEventKind kind)
    {
        GroupMessage image = await PublishImageAsync();
        GroupMessage other = await PublishImageAsync();
        string path = await FetchAsync(image);
        string otherPath = await FetchAsync(other);

        await _sandbox.PublishAsync(kind, image, _token);

        Assert.False(File.Exists(path));
        Assert.True(File.Exists(otherPath));
    }

    [Theory(DisplayName = "Зміну чи видалення під час розриву видно з історії; незмінене зображення лишається")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ReadMissed_WhenImageChanged(bool isEdited)
    {
        GroupMessage image = await PublishImageAsync();
        GroupMessage other = await PublishImageAsync();
        string path = await FetchAsync(image);
        string otherPath = await FetchAsync(other);
        ReplaceSilently(image, isEdited);

        await _sandbox.RestoreConnectionAsync(_token);

        Assert.False(File.Exists(path));
        Assert.True(File.Exists(otherPath));
    }

    [Fact(DisplayName = "Зображення замінили посеред завантаження: агент отримує нове")]
    public async Task Fetch_WhenImageChangedMeanwhile()
    {
        const int expectedCount = 2;
        TaskCompletionSource gate = new();
        GroupMessage image = await PublishImageAsync();
        _sandbox.Group.DownloadGate = gate.Task;
        Task<string> fetching = FetchAsync(image).AsTask();
        await WaitDownloadAsync();

        await _sandbox.PublishAsync(GroupEventKind.Edited, image, _token);
        gate.SetResult();
        string path = await fetching;

        Assert.True(File.Exists(path));
        Assert.Equal(expectedCount, _sandbox.Group.DownloadCount);
    }

    [Fact(DisplayName = "Збій стирання назовні не виходить, а наступне порівняння з історією пробує ще раз")]
    public async Task Accept_WhenRemovalFails()
    {
        const int expectedCount = 2;
        GroupMessage image = await PublishImageAsync();
        GroupMessage edited = image with { EditedAt = image.SentAt };
        ImageQuery query = new() { GroupId = image.GroupId, MessageId = image.Id };
        IImageFolder folder = Substitute.For<IImageFolder>();
        folder.RemoveFileAsync(query, _token).Returns(_ => ValueTask.FromException(new IOException()));
        ChangedImageCleaner cleaner = new(folder, NullLogger<ChangedImageCleaner>.Instance);
        GroupEvent edit = new()
        {
            Kind = GroupEventKind.Edited,
            GroupId = image.GroupId,
            MessageId = image.Id,
            Message = edited,
        };
        MessageBatch history = new()
        {
            GroupId = image.GroupId,
            Kind = MessageBatchKind.History,
            Messages = [edited],
        };

        await cleaner.AcceptEventAsync(edit, _token);
        await cleaner.AcceptHistoryAsync(history, _token);

        await folder.Received(expectedCount).RemoveFileAsync(query, _token);
    }

    private void ReplaceSilently(GroupMessage image, bool isEdited)
    {
        if (isEdited)
        {
            GroupMessage edited = image with { EditedAt = image.SentAt + EditDelay };
            _sandbox.Group.ReplaceMessage(edited);
        }
        else
        {
            _sandbox.Group.Delete(image);
        }
    }

    private async ValueTask<GroupMessage> PublishImageAsync()
    {
        GroupMessage draft = _sandbox.Group.AddMessage(FakeGroup.OwnerId, "макет");
        GroupMessage image = _sandbox.Group.AddAttachment(draft, AttachmentKind.Image);
        await _sandbox.PublishAsync(image, _token);
        return image;
    }

    private async ValueTask WaitDownloadAsync()
    {
        TimeSpan timeout = TimeSpan.FromSeconds(10);
        TimeSpan pause = TimeSpan.FromMilliseconds(10);
        using CancellationTokenSource cancellation = new(timeout);
        while (_sandbox.Group.DownloadCount == 0)
        {
            await Task.Delay(pause, cancellation.Token);
        }
    }

    private ValueTask<string> FetchAsync(GroupMessage image)
    {
        ImageRequest request = new() { Session = HostSandbox.BuildSession(Chat), MessageId = image.Id };
        return _sandbox.Agents.DownloadImageAsync(request, _token);
    }
}
