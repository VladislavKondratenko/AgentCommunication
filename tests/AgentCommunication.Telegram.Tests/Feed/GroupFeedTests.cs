using AgentCommunication.Domain.Errors;
using AgentCommunication.Telegram.Feed;
using NSubstitute;
using Xunit;

namespace AgentCommunication.Telegram.Tests.Feed;

public sealed class GroupFeedTests
{
    private const long GroupId = -1000000000042;
    private const long RemovedGroupId = -1000000000099;

    [Fact(DisplayName = "Подія групи, яку прибрали з білого списку, до читача не доходить")]
    public async Task ReadAllAsync_WhenGroupIsRemovedFromWhitelist()
    {
        IGroupWhitelist whitelist = Substitute.For<IGroupWhitelist>();
        whitelist.IsAllowed(GroupId).Returns(true);
        GroupFeed feed = new(whitelist);
        await using IAsyncEnumerator<GroupEvent> reader = feed.ReadAllAsync(CancellationToken.None).GetAsyncEnumerator();
        ValueTask<bool> reading = reader.MoveNextAsync();

        feed.Publish(BuildEvent(RemovedGroupId));
        feed.Publish(BuildEvent(GroupId));
        bool hasEvent = await reading;

        Assert.True(hasEvent);
        Assert.Equal(GroupId, reader.Current.GroupId);
    }

    [Fact(DisplayName = "Втрата подій завершує читання помилкою, а наступне читання працює")]
    public async Task ReadAllAsync_WhenEventsAreLost()
    {
        IGroupWhitelist whitelist = Substitute.For<IGroupWhitelist>();
        whitelist.IsAllowed(GroupId).Returns(true);
        GroupFeed feed = new(whitelist);
        await using IAsyncEnumerator<GroupEvent> reader = feed.ReadAllAsync(CancellationToken.None).GetAsyncEnumerator();
        ValueTask<bool> reading = reader.MoveNextAsync();

        feed.CloseReaders();
        DomainException exception = await Assert.ThrowsAsync<DomainException>(() => reading.AsTask());
        await using IAsyncEnumerator<GroupEvent> nextReader = feed.ReadAllAsync(CancellationToken.None).GetAsyncEnumerator();
        ValueTask<bool> nextReading = nextReader.MoveNextAsync();
        feed.Publish(BuildEvent(GroupId));
        bool hasEvent = await nextReading;

        Assert.Equal(ErrorCode.TelegramFailed, exception.Code);
        Assert.True(hasEvent);
    }

    [Fact(DisplayName = "Читач, що відстав і переповнив чергу, отримує прийняте, а потім помилку")]
    public async Task ReadAllAsync_WhenReaderIsTooSlow()
    {
        const int moreThanCapacity = 10_100;
        IGroupWhitelist whitelist = Substitute.For<IGroupWhitelist>();
        whitelist.IsAllowed(GroupId).Returns(true);
        GroupFeed feed = new(whitelist);
        await using IAsyncEnumerator<GroupEvent> reader = feed.ReadAllAsync(CancellationToken.None).GetAsyncEnumerator();
        ValueTask<bool> reading = reader.MoveNextAsync();
        for (int count = 0; count < moreThanCapacity; count++)
        {
            feed.Publish(BuildEvent(GroupId));
        }

        await reading;
        DomainException exception = await Assert.ThrowsAsync<DomainException>(() => ReadToEndAsync(reader));

        Assert.Equal(ErrorCode.TelegramFailed, exception.Code);
    }

    private static async Task ReadToEndAsync(IAsyncEnumerator<GroupEvent> reader)
    {
        while (await reader.MoveNextAsync())
        {
        }
    }

    private static GroupEvent BuildEvent(long groupId) =>
        new() { Kind = GroupEventKind.Deleted, GroupId = groupId, MessageId = 1 };
}
