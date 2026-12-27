using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Tests.Features.Claims.Mocks;
using AgentCommunication.Protocol.Agents;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Delivery;

public sealed class AlbumTests : IAsyncLifetime
{
    private const string Chat = "chat";
    private const string TaskText = "#задача Зробити за макетами";
    private const long AlbumId = 900;

    private readonly HostSandbox _sandbox = new();
    private readonly CancellationToken _token = CancellationToken.None;

    public async Task InitializeAsync()
    {
        await _sandbox.ReadMissedAsync(_token);
    }

    public Task DisposeAsync()
    {
        _sandbox.Dispose();
        return Task.CompletedTask;
    }

    [Fact(DisplayName = "Задача з альбомом називає всі його зображення, навіть ті, що прийшли після підпису й нікому не дісталися")]
    public async Task Read_WhenTaskHasAlbum()
    {
        GroupMessage task = await PublishImageAsync(FakeGroup.OwnerId, TaskText, AlbumId);
        GroupMessage second = await PublishImageAsync(FakeGroup.OwnerId, string.Empty, AlbumId);
        GroupMessage third = await PublishImageAsync(FakeGroup.OwnerId, string.Empty, AlbumId);

        IReadOnlyList<InboxMessage> received = await _sandbox.ReadAsync(Chat, _token);

        InboxMessage message = Assert.Single(received);
        Assert.Equal(task, message.Message);
        Assert.Equal([task.Id, second.Id, third.Id], message.AlbumImageIds);
        Assert.Null(message.AlbumFileIds);
    }

    [Fact(DisplayName = "Файли, надіслані разом, названо всі; картинка, надіслана серед них файлом, — окремим переліком")]
    public async Task Read_WhenTaskHasFiles()
    {
        GroupMessage task = _sandbox.Group.AddAlbumFile(FakeGroup.OwnerId, TaskText, AlbumId);
        GroupMessage second = _sandbox.Group.AddAlbumFile(FakeGroup.OwnerId, string.Empty, AlbumId);
        GroupMessage picture = _sandbox.Group.AddAlbumImage(FakeGroup.OwnerId, string.Empty, AlbumId);
        await _sandbox.PublishAsync(task, _token);
        await _sandbox.PublishAsync(second, _token);
        await _sandbox.PublishAsync(picture, _token);

        IReadOnlyList<InboxMessage> received = await _sandbox.ReadAsync(Chat, _token);

        InboxMessage message = Assert.Single(received);
        Assert.Equal([task.Id, second.Id], message.AlbumFileIds);
        Assert.Equal([picture.Id], message.AlbumImageIds);
    }

    [Fact(DisplayName = "Згода на чужу задачу з кількома файлами називає їх усі (X58)")]
    public async Task Read_WhenAnsweredTaskHasFiles()
    {
        GroupMessage task = _sandbox.Group.AddAlbumFile(FakeGroup.ColleagueId, TaskText, AlbumId);
        GroupMessage second = _sandbox.Group.AddAlbumFile(FakeGroup.ColleagueId, string.Empty, AlbumId);
        GroupMessage reply = _sandbox.Group.AddReply(FakeGroup.OwnerId, "додай", task.Id);
        await _sandbox.PublishAsync(task, _token);
        await _sandbox.PublishAsync(second, _token);
        await _sandbox.PublishAsync(reply, _token);

        IReadOnlyList<InboxMessage> received = await _sandbox.ReadAsync(Chat, _token);

        InboxMessage message = Assert.Single(received);
        Assert.Equal(task, message.AnsweredTask);
        Assert.Equal([task.Id, second.Id], message.AlbumFileIds);
    }

    [Theory(DisplayName = "Згодою є відповідь на будь-який файл альбому, хоч би де стояв підпис із задачею (X58)")]
    [InlineData(true, 0)]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    [InlineData(false, 1)]
    public async Task Read_WhenAlbumItemIsAnswered(bool isCaptionFirst, int answeredIndex)
    {
        string[] captions = isCaptionFirst ? [TaskText, string.Empty] : [string.Empty, TaskText];
        GroupMessage[] files = [.. captions.Select(x => _sandbox.Group.AddAlbumFile(FakeGroup.ColleagueId, x, AlbumId))];
        GroupMessage reply = _sandbox.Group.AddReply(FakeGroup.OwnerId, "додай", files[answeredIndex].Id);
        await _sandbox.PublishAsync(files[0], _token);
        await _sandbox.PublishAsync(files[1], _token);
        await _sandbox.PublishAsync(reply, _token);

        IReadOnlyList<InboxMessage> received = await _sandbox.ReadAsync(Chat, _token);

        InboxMessage message = Assert.Single(received);
        GroupMessage task = files.Single(x => x.Text == TaskText);
        IEnumerable<long> fileIds = files.Select(x => x.Id);
        Assert.Equal(reply, message.Message);
        Assert.Equal(task, message.AnsweredTask);
        Assert.Equal(fileIds, message.AlbumFileIds);
    }

    [Theory(DisplayName = "Чуже зображення чи інший альбом до переліку не потрапляють")]
    [InlineData(FakeGroup.ColleagueId, AlbumId)]
    [InlineData(FakeGroup.OwnerId, AlbumId + 1)]
    public async Task Read_WhenOtherImageIsNear(long authorId, long albumId)
    {
        await PublishImageAsync(FakeGroup.OwnerId, TaskText, AlbumId);
        await PublishImageAsync(authorId, string.Empty, albumId);

        IReadOnlyList<InboxMessage> received = await _sandbox.ReadAsync(Chat, _token);

        InboxMessage message = Assert.Single(received);
        Assert.Null(message.AlbumImageIds);
    }

    private async ValueTask<GroupMessage> PublishImageAsync(long authorId, string text, long albumId)
    {
        GroupMessage message = _sandbox.Group.AddAlbumImage(authorId, text, albumId);
        await _sandbox.PublishAsync(message, _token);
        return message;
    }
}
