using AgentCommunication.Domain.Messages;
using AgentCommunication.Telegram.Gateway;
using AgentCommunication.Telegram.Tests.Mocks;
using NSubstitute;
using TL;
using Xunit;

namespace AgentCommunication.Telegram.Tests.Gateway;

public sealed class SignalListenerTests
{
    private const long ChannelId = 42;
    private const long ForeignChannelId = 99;
    private const long GroupId = -1000000000042;
    private const long AuthorId = 502;
    private const int MessageId = 7;
    private const int Position = 11;
    private const string PhoneNumber = "380000000000";

    private readonly SignalQueue _signals = new();
    private readonly LibraryCallRunner _calls = new(TimeProvider.System);
    private readonly SignalListener _listener;

    private User? _owner = OwnerSamples.BuildOwner();

    public SignalListenerTests()
    {
        IGroupWhitelist whitelist = Substitute.For<IGroupWhitelist>();
        whitelist.IsAllowed(GroupId).Returns(true);
        _listener = new(whitelist, _signals, new TranscriptInbox(), _calls, () => _owner);
    }

    [Fact(DisplayName = "Нове повідомлення дозволеної групи стає подією без номера телефону автора, чуже зникає")]
    public async Task AcceptUpdates_WhenMessagesAreNew()
    {
        UpdateNewChannelMessage foreign = BuildAdded(ForeignChannelId);
        UpdateNewChannelMessage allowed = BuildAdded(ChannelId);

        await _listener.AcceptUpdates(BuildUpdates(foreign, allowed));

        GatewaySignal signal = await ReadSignalAsync();
        GroupEvent added = Assert.Single(signal.Events);
        GroupMessage message = Assert.IsType<GroupMessage>(added.Message);
        Assert.Equal(GroupEventKind.Added, added.Kind);
        Assert.Equal(Position, signal.Position);
        Assert.Equal(GroupId, message.GroupId);
        Assert.Equal(AuthorId, message.AuthorId);
        Assert.Equal("Olena Petrenko", message.AuthorName);
        Assert.DoesNotContain(PhoneNumber, message.ToString(), StringComparison.Ordinal);
    }

    [Fact(DisplayName = "Нове повідомлення знає, що на його початку згадано власника")]
    public async Task AcceptUpdates_WhenOwnerIsMentioned()
    {
        const string mentionText = $"@{OwnerSamples.MainUsername}";
        MessageEntityMention mention = new() { offset = 0, length = mentionText.Length };
        Message source = MediaSamples.BuildMessage(media: null);
        source.message = $"{mentionText} полагодь вхід";
        source.entities = [mention];
        UpdateNewChannelMessage added = new() { message = source, pts = Position, pts_count = 1 };

        await _listener.AcceptUpdates(BuildUpdates(added));

        GatewaySignal signal = await ReadSignalAsync();
        GroupEvent groupEvent = Assert.Single(signal.Events);
        Assert.Equal(MessageAddressee.Owner, groupEvent.Message?.Addressee);
    }

    [Fact(DisplayName = "Акаунт ще не названо: замість повідомлення з невідомим адресатом — прохання дочитати групу")]
    public async Task AcceptUpdates_WhenOwnerIsUnknown()
    {
        Updates updates = BuildUpdates(BuildAdded(ChannelId));
        _owner = null;

        await _listener.AcceptUpdates(updates);

        GatewaySignal signal = await ReadSignalAsync();
        Assert.Equal(GatewaySignalKind.GroupOutdated, signal.Kind);
        Assert.Equal(GroupId, signal.GroupId);
        Assert.Empty(signal.Events);
    }

    [Fact(DisplayName = "Видалення дає подію на кожен id")]
    public async Task AcceptUpdates_WhenMessagesAreDeleted()
    {
        int[] deletedIds = [3, 4];
        UpdateDeleteChannelMessages deleted = new()
        {
            channel_id = ChannelId,
            messages = deletedIds,
            pts = Position,
            pts_count = deletedIds.Length,
        };

        await _listener.AcceptUpdates(BuildUpdates(deleted));

        GatewaySignal signal = await ReadSignalAsync();
        IEnumerable<int> eventIds = signal.Events.Select(x => (int)x.MessageId);
        Assert.Equal(deletedIds, eventIds);
        Assert.All(signal.Events, x => Assert.Equal(GroupEventKind.Deleted, x.Kind));
    }

    [Fact(DisplayName = "Втрата з'єднання завершує читання сигналів винятком")]
    public async Task AcceptNotice_WhenReactorFails()
    {
        await _listener.AcceptNotice(new ReactorError());

        GatewayException exception = await Assert.ThrowsAsync<GatewayException>(ReadSignalAsync);

        Assert.Equal(GatewayFailure.Unavailable, exception.Failure);
    }

    [Fact(DisplayName = "Втрата з'єднання завершує й вхід, що чекає на людину")]
    public async Task AcceptNotice_WhenReactorFailsDuringLogin()
    {
        TimeSpan waitLimit = TimeSpan.FromSeconds(10);
        TaskCompletionSource<int> scan = new();
        _calls.AcceptQuestion();
        Task<int> login = _calls.RunLoginAsync(() => scan.Task, CancellationToken.None).AsTask();

        await _listener.AcceptNotice(new ReactorError());

        GatewayException exception = await Assert.ThrowsAsync<GatewayException>(() => login.WaitAsync(waitLimit));
        Assert.Equal(GatewayFailure.Unavailable, exception.Failure);
    }

    [Fact(DisplayName = "Власник змінив ім'я користувача: нове діє одразу, старе вже ні, а чуже його не змінює")]
    public async Task AcceptUpdates_WhenUsernameChanged()
    {
        const string newUsername = "olena_new";
        const string foreignUsername = "ivan";
        UpdateUserName change = BuildRenaming(OwnerSamples.Id, newUsername);
        UpdateUserName foreignChange = BuildRenaming(OwnerSamples.Id + 1, foreignUsername);

        await _listener.AcceptUpdates(BuildShort(change));
        await _listener.AcceptUpdates(BuildShort(foreignChange));

        Assert.Equal([newUsername], _owner?.ActiveUsernames);
    }

    private static UpdateShort BuildShort(Update update) => new() { update = update };

    private static UpdateUserName BuildRenaming(long userId, string newUsername)
    {
        Username username = new() { username = newUsername, flags = Username.Flags.active };
        return new() { user_id = userId, usernames = [username] };
    }

    private static UpdateNewChannelMessage BuildAdded(long channelId)
    {
        Message message = new()
        {
            id = MessageId,
            peer_id = new PeerChannel { channel_id = channelId },
            from_id = new PeerUser { user_id = AuthorId },
            message = "text",
            date = DateTime.UnixEpoch,
        };
        return new() { message = message, pts = Position, pts_count = 1 };
    }

    private static Updates BuildUpdates(params Update[] updates)
    {
        User author = new() { id = AuthorId, first_name = "Olena", last_name = "Petrenko", phone = PhoneNumber };
        return new() { updates = updates, users = new() { [AuthorId] = author }, chats = [] };
    }

    private async Task<GatewaySignal> ReadSignalAsync()
    {
        await using IAsyncEnumerator<GatewaySignal> reader =
            _signals.ReadAllAsync(CancellationToken.None).GetAsyncEnumerator();
        await reader.MoveNextAsync();
        return reader.Current;
    }
}
