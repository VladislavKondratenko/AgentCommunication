using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Claims.Storage;
using AgentCommunication.Host.Features.Delivery.Inbox;
using AgentCommunication.Host.Tests.Features.Claims.Mocks;
using AgentCommunication.Protocol.Agents;
using AgentCommunication.Telegram;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Delivery;

public sealed class MessageDeliveryTests : IAsyncLifetime
{
    private const string FirstChat = "chat-1";
    private const string SecondChat = "chat-2";
    private const string Zone = "src/Claims";
    private const string ReplyText = "Чи робота ще жива?";
    private const string TaskText = "#задача Полагодити вхід";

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

    [Fact(DisplayName = "Відповідь на заявку отримує лише чат, що її подав, один раз і після перезапуску")]
    public async Task Reply_WhenFromColleague()
    {
        SubmitClaimResult claim = await _sandbox.SubmitAsync(FirstChat, Zone, _token);
        GroupMessage reply = _sandbox.Group.AddReply(FakeGroup.ColleagueId, ReplyText, claim.ClaimId);
        await _sandbox.PublishAsync(reply, _token);
        _sandbox.ReopenServices();

        IReadOnlyList<InboxMessage> otherChat = await _sandbox.ReadAsync(SecondChat, _token);
        IReadOnlyList<InboxMessage> firstRead = await _sandbox.ReadAsync(FirstChat, _token);
        IReadOnlyList<InboxMessage> secondRead = await _sandbox.ReadAsync(FirstChat, _token);

        InboxMessage received = Assert.Single(firstRead);
        Assert.Equal(InboxMessageKind.ReplyToClaim, received.Kind);
        Assert.Equal(reply, received.Message);
        Assert.False(received.IsFromOwner);
        Assert.Empty(otherChat);
        Assert.Empty(secondRead);
    }

    [Theory(DisplayName = "Відповідь агента того самого власника доставляється з іншого чату, але не самому собі")]
    [InlineData(SecondChat, true)]
    [InlineData(FirstChat, false)]
    public async Task Reply_WhenFromAgentOfOwner(string replyingChat, bool isDelivered)
    {
        SubmitClaimResult claim = await _sandbox.SubmitAsync(FirstChat, Zone, _token);
        // Подія приходить раніше, ніж надсилання дізнається id: доставка має дочекатися його.
        Task delivering = Task.CompletedTask;
        _sandbox.Group.AfterPublished = message => delivering = _sandbox.PublishAsync(message, _token).AsTask();

        await SendReplyAsync(replyingChat, claim.ClaimId);
        await delivering;
        IReadOnlyList<InboxMessage> received = await _sandbox.ReadAsync(FirstChat, _token);

        bool hasReply = received.Any(x => x.Kind is InboxMessageKind.ReplyToClaim);
        Assert.Equal(isDelivered, hasReply);
    }

    [Fact(DisplayName = "Перемовини двосторонні: автор заявки і той, хто йому відповів, отримують по одному листу")]
    public async Task Reply_WhenAgentsNegotiate()
    {
        SubmitClaimResult claim = await _sandbox.SubmitAsync(FirstChat, Zone, _token);
        List<GroupMessage> replies = [];
        _sandbox.Group.AfterPublished = replies.Add;
        await SendReplyAsync(SecondChat, claim.ClaimId);
        await SendReplyAsync(FirstChat, replies[0].Id);
        await _sandbox.PublishAsync(replies[0], _token);
        await _sandbox.PublishAsync(replies[1], _token);

        IReadOnlyList<InboxMessage> first = await _sandbox.ReadAsync(FirstChat, _token);
        IReadOnlyList<InboxMessage> second = await _sandbox.ReadAsync(SecondChat, _token);

        InboxMessage toClaim = Assert.Single(first);
        InboxMessage toMessage = Assert.Single(second);
        Assert.Equal(InboxMessageKind.ReplyToClaim, toClaim.Kind);
        Assert.Equal(replies[0], toClaim.Message);
        Assert.Equal(InboxMessageKind.ReplyToMessage, toMessage.Kind);
        Assert.Equal(replies[1], toMessage.Message);
    }

    [Fact(DisplayName = "Пізніша заявка з перетином приходить чатові один раз, без перетину — не приходить")]
    public async Task Claim_WhenOverlapsWithActiveClaim()
    {
        await _sandbox.SubmitAsync(FirstChat, Zone, _token);
        await _sandbox.SubmitAsync(FirstChat, "src", _token);
        GroupMessage unrelated = _sandbox.AddColleagueClaim("docs");
        GroupMessage overlapping = _sandbox.AddColleagueClaim(Zone);
        await _sandbox.PublishAsync(unrelated, _token);
        await _sandbox.PublishAsync(overlapping, _token);
        await _sandbox.PublishAsync(overlapping, _token);

        IReadOnlyList<InboxMessage> received = await _sandbox.ReadAsync(FirstChat, _token);

        InboxMessage message = Assert.Single(received);
        Assert.Equal(InboxMessageKind.OverlappingClaim, message.Kind);
        Assert.Equal(overlapping, message.Message);
    }

    [Fact(DisplayName = "Про перетин дізнаються обидва чати одного власника: пізніший — у відповіді, раніший — листом")]
    public async Task Claim_WhenChatsOfOwnerOverlap()
    {
        SubmitClaimResult first = await _sandbox.SubmitAsync(FirstChat, Zone, _token);
        Task delivering = Task.CompletedTask;
        _sandbox.Group.AfterPublished = message => delivering = _sandbox.PublishAsync(message, _token).AsTask();

        SubmitClaimResult second = await _sandbox.SubmitAsync(SecondChat, Zone, _token);
        await delivering;
        IReadOnlyList<InboxMessage> firstInbox = await _sandbox.ReadAsync(FirstChat, _token);
        IReadOnlyList<InboxMessage> secondInbox = await _sandbox.ReadAsync(SecondChat, _token);

        long reportedId = Assert.Single(second.Overlaps).Other.Id;
        InboxMessage received = Assert.Single(firstInbox);
        Assert.Equal(first.ClaimId, reportedId);
        Assert.Equal(second.ClaimId, received.Message.Id);
        Assert.Empty(secondInbox);
    }

    [Theory(DisplayName = "Задачу отримує рівно один чат; чужа позначена, щоб показати її власникові")]
    [InlineData(FakeGroup.OwnerId, true)]
    [InlineData(FakeGroup.ColleagueId, false)]
    public async Task Task_WhenChatsAreOpen(long authorId, bool isFromOwner)
    {
        await _sandbox.ReadAsync(FirstChat, _token);
        await _sandbox.ReadAsync(SecondChat, _token);
        GroupMessage task = _sandbox.Group.AddMessage(authorId, TaskText);
        await _sandbox.PublishAsync(task, _token);

        IReadOnlyList<InboxMessage> first = await _sandbox.ReadAsync(FirstChat, _token);
        IReadOnlyList<InboxMessage> second = await _sandbox.ReadAsync(SecondChat, _token);

        InboxMessage received = Assert.Single([.. first, .. second]);
        Assert.Equal(InboxMessageKind.Task, received.Kind);
        Assert.Equal(isFromOwner, received.IsFromOwner);
    }

    [Fact(DisplayName = "Без відкритих чатів задача чекає на диску до першого")]
    public async Task Task_WhenNoChats()
    {
        GroupMessage task = _sandbox.Group.AddMessage(FakeGroup.OwnerId, TaskText);
        await _sandbox.PublishAsync(task, _token);
        _sandbox.ReopenServices();

        IReadOnlyList<InboxMessage> first = await _sandbox.ReadAsync(FirstChat, _token);
        IReadOnlyList<InboxMessage> second = await _sandbox.ReadAsync(SecondChat, _token);

        Assert.Single(first);
        Assert.Empty(second);
    }

    [Fact(DisplayName = "Чат, що звертався щойно, але без каналу, задачі не тримає: її забирає перший, хто звернеться")]
    public async Task Task_WhenNobodyIsReachable()
    {
        await _sandbox.ReadAsync(FirstChat, _token);
        GroupMessage task = _sandbox.Group.AddMessage(FakeGroup.OwnerId, TaskText);
        await _sandbox.PublishAsync(task, _token);

        DeliveryState state = _sandbox.GetService<IStateStore<DeliveryState>>().GetState();
        IReadOnlyList<InboxMessage> second = await _sandbox.ReadAsync(SecondChat, _token);
        IReadOnlyList<InboxMessage> first = await _sandbox.ReadAsync(FirstChat, _token);

        Letter letter = Assert.Single(state.Letters);
        Assert.Null(letter.SessionId);
        Assert.Single(second);
        Assert.Empty(first);
    }

    [Fact(DisplayName = "Редагування не доставляє повідомлення вдруге й не робить із нього нової задачі")]
    public async Task Edit_WhenTaskIsDelivered()
    {
        GroupMessage task = _sandbox.Group.AddMessage(FakeGroup.OwnerId, TaskText);
        GroupMessage edited = task with { Text = "#задача Інша", EditedAt = task.SentAt };
        await _sandbox.PublishAsync(task, _token);
        await _sandbox.ReadAsync(FirstChat, _token);

        await _sandbox.PublishAsync(GroupEventKind.Edited, edited, _token);
        IReadOnlyList<InboxMessage> received = await _sandbox.ReadAsync(FirstChat, _token);

        Assert.Empty(received);
    }

    private ValueTask SendReplyAsync(string sessionId, long messageId)
    {
        ReplyRequest request = new()
        {
            Session = HostSandbox.BuildSession(sessionId),
            MessageId = messageId,
            Text = ReplyText,
        };
        return _sandbox.Agents.SendReplyAsync(request, _token);
    }
}
