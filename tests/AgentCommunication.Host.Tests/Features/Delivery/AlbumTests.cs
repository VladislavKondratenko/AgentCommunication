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
