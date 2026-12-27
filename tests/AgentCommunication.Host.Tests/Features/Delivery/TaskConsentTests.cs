using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Tests.Features.Claims.Mocks;
using AgentCommunication.Host.Tests.Features.Delivery.Mocks;
using AgentCommunication.Protocol.Agents;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Delivery;

public sealed class TaskConsentTests : IAsyncLifetime
{
    private const string Chat = "chat";
    private const string TaskText = "#task Додай ці файли";
    private const string Consent = "додай";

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

    [Theory(DisplayName = "Чужа задача з вкладенням, власник відповів «додай»: чат прокидається й бачить обидва тексти одним листом")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Consent_WhenTaskHasAttachment(bool isOrchestrated)
    {
        await OpenChatAsync(isOrchestrated);
        GroupMessage draft = _sandbox.Group.AddMessage(FakeGroup.ColleagueId, TaskText);
        GroupMessage task = _sandbox.Group.AddAttachment(draft, AttachmentKind.File);
        await _sandbox.PublishAsync(task);
        await _sandbox.SendSignalsAsync(_token);
        int signalCountBefore = _sandbox.Messenger.Sent.Count;

        GroupMessage reply = await PublishReplyAsync(FakeGroup.OwnerId, Consent, task);
        await _sandbox.SendSignalsAsync(_token);
        InboxMessage message = await ReadSingleAsync();

        SentSignal signal = Assert.Single(_sandbox.Messenger.Sent);
        Assert.Equal(0, signalCountBefore);
        Assert.Contains($"(повідомлення {reply.Id})", signal.Text, StringComparison.Ordinal);
        AssertConsent(reply, task, message);
    }

    [Fact(DisplayName = "Чат уже прочитав чужу задачу: згода однаково приходить разом із її текстом")]
    public async Task Consent_WhenTaskIsRead()
    {
        await _sandbox.OpenChannelAsync(Chat, _token);
        GroupMessage task = await PublishTaskAsync(MessageAddressee.None);
        await ReadSingleAsync();

        GroupMessage reply = await PublishReplyAsync(FakeGroup.OwnerId, Consent, task);
        await _sandbox.SendSignalsAsync(_token);
        InboxMessage message = await ReadSingleAsync();

        Assert.Single(_sandbox.Messenger.Sent);
        AssertConsent(reply, task, message);
    }

    [Theory(DisplayName = "Згода діє й на задачу, адресовану іншому, і тоді, коли сама є задачею")]
    [InlineData(MessageAddressee.Other, Consent)]
    [InlineData(MessageAddressee.Owner, "#task Додай, але без архівів")]
    public async Task Consent_WhenItVaries(MessageAddressee addressee, string text)
    {
        await _sandbox.OpenChannelAsync(Chat, _token);
        GroupMessage task = await PublishTaskAsync(addressee);

        GroupMessage reply = await PublishReplyAsync(FakeGroup.OwnerId, text, task);
        InboxMessage message = await ReadSingleAsync();

        AssertConsent(reply, task, message);
    }

    [Fact(DisplayName = "Задача й згода надійшли разом після розриву: лист один")]
    public async Task Consent_WhenConnectionIsRestored()
    {
        GroupMessage task = _sandbox.Group.AddMessage(FakeGroup.ColleagueId, TaskText);
        GroupMessage reply = _sandbox.Group.AddReply(FakeGroup.OwnerId, Consent, task.Id);

        await _sandbox.RestoreConnectionAsync(_token);
        InboxMessage message = await ReadSingleAsync();

        AssertConsent(reply, task, message);
    }

    [Fact(DisplayName = "Голосова згода приходить із розшифровкою")]
    public async Task Consent_WhenItIsVoice()
    {
        _sandbox.Group.Transcript = Consent;
        GroupMessage task = await PublishTaskAsync(MessageAddressee.None);
        GroupMessage draft = _sandbox.Group.AddReply(FakeGroup.OwnerId, string.Empty, task.Id);
        GroupMessage voice = _sandbox.Group.AddAttachment(draft, AttachmentKind.Voice);

        await _sandbox.PublishAsync(voice);
        InboxMessage message = await ReadSingleAsync();

        Assert.Equal(InboxMessageKind.Task, message.Kind);
        Assert.Equal(Consent, message.Message.Attachment?.Transcript);
        Assert.Equal(task, message.AnsweredTask);
    }

    [Fact(DisplayName = "Дві відповіді на ту саму задачу отримує один чат, хоч вільний і інший")]
    public async Task Consent_WhenItIsRepeated()
    {
        const string otherChat = "other";
        await _sandbox.OpenChannelAsync(otherChat, _token);
        await _sandbox.OpenChannelAsync(Chat, _token);
        GroupMessage task = await PublishTaskAsync(MessageAddressee.None);

        await PublishReplyAsync(FakeGroup.OwnerId, Consent, task);
        await _sandbox.SendSignalsAsync(_token);
        await PublishReplyAsync(FakeGroup.OwnerId, "у теку web", task);
        await _sandbox.SendSignalsAsync(_token);
        IReadOnlyList<InboxMessage> first = await _sandbox.OpenChatAsync(Chat, _token);
        IReadOnlyList<InboxMessage> second = await _sandbox.OpenChatAsync(otherChat, _token);

        const int replyCount = 2;
        Assert.Equal(replyCount, Math.Max(first.Count, second.Count));
        Assert.Equal(replyCount, first.Count + second.Count);
    }

    [Theory(DisplayName = "Відповідь третьої людини чи агента й відповідь на звичайну розмову згодою не є")]
    [InlineData(FakeGroup.ColleagueId, Consent, TaskText)]
    [InlineData(FakeGroup.OwnerId, "🤖 додаю", TaskText)]
    [InlineData(FakeGroup.OwnerId, Consent, "Хто додасть файли?")]
    [InlineData(FakeGroup.OwnerId, Consent, "🤖 #task Додай ці файли")]
    public async Task Reply_WhenItIsNotConsent(long authorId, string text, string targetText)
    {
        const long authorOfTaskId = 3;
        await _sandbox.SetOrchestratorAsync(Chat, _token);
        GroupMessage target = _sandbox.Group.AddMessage(authorOfTaskId, targetText);
        await _sandbox.PublishAsync(target);
        await _sandbox.OpenChatAsync(Chat, _token);

        await PublishReplyAsync(authorId, text, target);
        IReadOnlyList<InboxMessage> received = await _sandbox.OpenChatAsync(Chat, _token);

        Assert.Empty(received);
    }

    [Fact(DisplayName = "Стікер у відповідь на чужу задачу згодою не є: сама задача лишається (X52)")]
    public async Task Reply_WhenItIsSticker()
    {
        GroupMessage task = await PublishTaskAsync(MessageAddressee.None);
        GroupMessage draft = _sandbox.Group.AddReply(FakeGroup.OwnerId, string.Empty, task.Id);
        GroupMessage sticker = _sandbox.Group.AddAttachment(draft, AttachmentKind.Other);

        await _sandbox.PublishAsync(sticker);
        InboxMessage message = await ReadSingleAsync();

        Assert.Equal(task, message.Message);
        Assert.False(message.IsFromOwner);
    }

    private static void AssertConsent(GroupMessage reply, GroupMessage task, InboxMessage message)
    {
        Assert.Equal(InboxMessageKind.Task, message.Kind);
        Assert.True(message.IsFromOwner);
        Assert.Equal(reply, message.Message);
        Assert.Equal(task, message.AnsweredTask);
    }

    private ValueTask OpenChatAsync(bool isOrchestrated)
    {
        return isOrchestrated
            ? _sandbox.SetOrchestratorAsync(Chat, _token)
            : _sandbox.OpenChannelAsync(Chat, _token);
    }

    private async ValueTask<GroupMessage> PublishTaskAsync(MessageAddressee addressee)
    {
        GroupMessage draft = _sandbox.Group.AddMessage(FakeGroup.ColleagueId, TaskText);
        GroupMessage task = draft with { Addressee = addressee };
        _sandbox.Group.ReplaceMessage(task);
        return await _sandbox.PublishAsync(task);
    }

    private ValueTask<GroupMessage> PublishReplyAsync(long authorId, string text, GroupMessage target)
    {
        GroupMessage reply = _sandbox.Group.AddReply(authorId, text, target.Id);
        return _sandbox.PublishAsync(reply);
    }

    private async ValueTask<InboxMessage> ReadSingleAsync()
    {
        IReadOnlyList<InboxMessage> received = await _sandbox.OpenChatAsync(Chat, _token);
        return Assert.Single(received);
    }
}
