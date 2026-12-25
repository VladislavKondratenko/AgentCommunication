using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Tests.Features.Claims.Mocks;
using AgentCommunication.Host.Tests.Features.Delivery.Mocks;
using AgentCommunication.Protocol.Agents;
using AgentCommunication.Telegram;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Delivery;

public sealed class OrchestratorLetterTests : IAsyncLifetime
{
    private const string Main = "main";
    private const string Worker = "worker";
    private const string Other = "other";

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

    [Fact(DisplayName = "Усі задачі — оркестраторові разом, навіть недосяжному й після 10 хвилин; інші чати їх не бачать")]
    public async Task Task_WhenOrchestratorIsAway()
    {
        const int expected = 2;
        await _sandbox.SetOrchestratorAsync(Main, _token);
        await _sandbox.CloseChatAsync(Main, _token);
        await _sandbox.OpenChatAsync(Worker, _token);
        await PublishAsync(FakeGroup.OwnerId, "#задача Перша", null);
        await PublishAsync(FakeGroup.ColleagueId, "#задача Друга", null);
        _sandbox.AdvanceTime(TimeSpan.FromHours(1));
        await _sandbox.SendSignalsAsync(_token);

        IReadOnlyList<InboxMessage> worker = await _sandbox.OpenChatAsync(Worker, _token);
        IReadOnlyList<InboxMessage> main = await _sandbox.OpenChatAsync(Main, _token);

        Assert.Empty(worker);
        Assert.Empty(_sandbox.Messenger.Sent);
        Assert.Equal(expected, main.Count);
        Assert.All(main, x => Assert.Equal(InboxMessageKind.Task, x.Kind));
    }

    [Theory(DisplayName = "Задача-відповідь — досяжному чатові, на чиє повідомлення; закритого заступає оркестратор")]
    [InlineData(false, Worker)]
    [InlineData(true, Main)]
    public async Task Task_WhenItIsReply(bool isClosed, string expectedChat)
    {
        await _sandbox.SetOrchestratorAsync(Main, _token);
        SubmitClaimResult claim = await _sandbox.SubmitAsync(Worker, "src", _token);
        await _sandbox.OpenChatAsync(Worker, _token);
        if (isClosed)
        {
            await _sandbox.CloseChatAsync(Worker, _token);
        }

        await PublishAsync(FakeGroup.OwnerId, "#задача Полагодити вхід", claim.ClaimId);
        await _sandbox.SendSignalsAsync(_token);

        SentSignal signal = Assert.Single(_sandbox.Messenger.Sent);
        Assert.Equal(expectedChat, signal.Address);
    }

    [Fact(DisplayName = "Призначений пізніше отримує задачу з черги, навіть уже віддану іншому, але не старі повідомлення")]
    public async Task Appoint_WhenLettersAreOld()
    {
        await _sandbox.OpenChatAsync(Worker, _token);
        GroupMessage task = await PublishAsync(FakeGroup.OwnerId, "#задача Полагодити вхід", null);
        await PublishAsync(FakeGroup.ColleagueId, "Усім привіт", null);
        await _sandbox.PublishAsync(_sandbox.AddColleagueClaim("docs"));
        await _sandbox.SendSignalsAsync(_token);

        await _sandbox.SetOrchestratorAsync(Main, _token);
        IReadOnlyList<InboxMessage> worker = await _sandbox.OpenChatAsync(Worker, _token);
        IReadOnlyList<InboxMessage> main = await _sandbox.OpenChatAsync(Main, _token);

        InboxMessage received = Assert.Single(main);
        Assert.Equal(task, received.Message);
        Assert.Empty(worker);
    }

    [Fact(DisplayName = "Після заміни непрочитане переходить новому оркестраторові, старий не отримує нічого")]
    public async Task Replace_WhenLettersAreUnread()
    {
        InboxMessageKind[] expected = [InboxMessageKind.Task, InboxMessageKind.PersonMessage, InboxMessageKind.ClaimNews];
        await _sandbox.SetOrchestratorAsync(Main, _token);
        await PublishAsync(FakeGroup.OwnerId, "#задача Полагодити вхід", null);
        await PublishAsync(FakeGroup.ColleagueId, "Усім привіт", null);
        await _sandbox.PublishAsync(_sandbox.AddColleagueClaim("docs"));

        await _sandbox.ReplaceOrchestratorAsync(Other, _token);
        IReadOnlyList<InboxMessage> old = await _sandbox.OpenChatAsync(Main, _token);
        IReadOnlyList<InboxMessage> current = await _sandbox.OpenChatAsync(Other, _token);

        IEnumerable<InboxMessageKind> kinds = current.Select(x => x.Kind);
        Assert.Empty(old);
        Assert.Equal(expected, kinds);
    }

    [Fact(DisplayName = "Людське повідомлення без адресата й відповідь на повідомлення власника будять оркестратора")]
    public async Task Person_WhenNotAddressed()
    {
        await _sandbox.SetOrchestratorAsync(Main, _token);
        GroupMessage question = await PublishAsync(FakeGroup.OwnerId, "Хто бере вхід?", null);
        GroupMessage answer = await PublishAsync(FakeGroup.ColleagueId, "Я", question.Id);
        await _sandbox.SendSignalsAsync(_token);

        IReadOnlyList<InboxMessage> received = await _sandbox.OpenChatAsync(Main, _token);

        IEnumerable<GroupMessage> messages = received.Select(x => x.Message);
        Assert.Single(_sandbox.Messenger.Sent);
        Assert.Equal([question, answer], messages);
        Assert.All(received, x => Assert.Equal(InboxMessageKind.PersonMessage, x.Kind));
    }

    [Fact(DisplayName = "Відповідь іншому авторові, на невідоме повідомлення й агентська розмова колег — нікому")]
    public async Task Message_WhenItIsForOthers()
    {
        const long unknownId = 999;
        await _sandbox.SetOrchestratorAsync(Main, _token);
        GroupMessage claim = _sandbox.AddColleagueClaim("docs");
        await PublishAsync(FakeGroup.OwnerId, "Гаразд", claim.Id);
        await PublishAsync(FakeGroup.ColleagueId, "🤖 Уточнюю", claim.Id);
        await PublishAsync(FakeGroup.ColleagueId, "Так", unknownId);
        await PublishAsync(FakeGroup.ColleagueId, "🤖 Без адресата", null);
        await PublishAsync(FakeGroup.OwnerId, "🤖 Беру: своє\nЗона: tests\nГілка: feature/own", null);
        GroupMessage question = _sandbox.Group.AddMessage(FakeGroup.OwnerId, "Хто бере вхід?");
        await PublishAsync(FakeGroup.OwnerId, "🤖 Беру я", question.Id);

        IReadOnlyList<InboxMessage> received = await _sandbox.OpenChatAsync(Main, _token);

        Assert.Empty(received);
    }

    [Fact(DisplayName = "Агентська відповідь на повідомлення власника, чат якого невідомий, — оркестраторові, але не власна")]
    public async Task Reply_WhenChatIsUnknown()
    {
        await _sandbox.SetOrchestratorAsync(Main, _token);
        GroupMessage question = await PublishAsync(FakeGroup.OwnerId, "Хто бере вхід?", null);
        await _sandbox.OpenChatAsync(Main, _token);
        GroupMessage answer = await PublishAsync(FakeGroup.ColleagueId, "🤖 Я беру", question.Id);
        await _sandbox.SendReplyAsync(Main, question.Id);

        IReadOnlyList<InboxMessage> received = await _sandbox.OpenChatAsync(Main, _token);

        InboxMessage message = Assert.Single(received);
        Assert.Equal(InboxMessageKind.ReplyToMessage, message.Kind);
        Assert.Equal(answer, message.Message);
    }

    [Theory(DisplayName = "Непрочитане людське повідомлення після редагування — в новій редакції, після видалення — зникає")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Person_WhenChanged(bool isDeleted)
    {
        await _sandbox.SetOrchestratorAsync(Main, _token);
        GroupMessage message = await PublishAsync(FakeGroup.ColleagueId, "Усім привіт", null);
        GroupMessage edited = message with { Text = "Усім па", EditedAt = message.SentAt };
        GroupMessage[] expected = isDeleted ? [] : [edited];
        GroupEventKind kind = isDeleted ? GroupEventKind.Deleted : GroupEventKind.Edited;

        await _sandbox.PublishAsync(kind, edited, _token);
        IReadOnlyList<InboxMessage> received = await _sandbox.OpenChatAsync(Main, _token);

        IEnumerable<GroupMessage> messages = received.Select(x => x.Message);
        Assert.Equal(expected, messages);
    }

    private ValueTask<GroupMessage> PublishAsync(long authorId, string text, long? replyToId)
    {
        GroupMessage message = _sandbox.Group.AddReply(authorId, text, replyToId);
        return _sandbox.PublishAsync(message);
    }
}
