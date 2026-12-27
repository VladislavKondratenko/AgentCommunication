using System.Globalization;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Claims.History;
using AgentCommunication.Host.Features.Claims.Sending;
using AgentCommunication.Host.Features.Delivery.Unanswered;
using AgentCommunication.Host.Tests.Features.Claims.Mocks;
using AgentCommunication.Host.Tests.Features.Delivery.Mocks;
using AgentCommunication.Protocol.Agents;
using AgentCommunication.Telegram;
using Microsoft.Extensions.Logging;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Delivery.Unanswered;

public sealed class UnansweredTaskWatcherTests : IAsyncLifetime
{
    private const string Chat = "chat";
    private const string TaskText = "#task Полагодити вхід";
    private const string ReplyText = "Уточнення";

    private static readonly TimeSpan AnswerPause = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan Moment = TimeSpan.FromSeconds(1);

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

    [Fact(DisplayName = "Без відповіді 5 хвилин — одне повідомлення відповіддю на задачу, мовою утиліти; раніше — нічого")]
    public async Task Check_WhenNobodyAnswers()
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en");
        GroupMessage task = await PublishAsync(FakeGroup.OwnerId, TaskText);

        await CheckAsync();
        _sandbox.AdvanceTime(AnswerPause - Moment);
        await CheckAsync();
        int earlyCount = _sandbox.Group.SentCount;
        _sandbox.AdvanceTime(Moment);
        await CheckAsync();
        await CheckAsync();

        OutgoingMessage notice = Assert.Single(_sandbox.Group.Outgoing);
        Assert.Equal(0, earlyCount);
        Assert.Equal(task.Id, notice.ReplyToId);
        Assert.StartsWith("⏳ Задачу ще ніхто не взяв", notice.Text, StringComparison.Ordinal);
    }

    [Theory(DisplayName = "Процес, що побачив задачу пізніше, чекає ще 5 хвилин; старшу за годину не згадує")]
    [InlineData(55, 1)]
    [InlineData(56, 0)]
    public async Task Check_WhenTaskIsSeenLate(int ageMinutes, int expectedCount)
    {
        TimeSpan age = TimeSpan.FromMinutes(ageMinutes);
        await PublishAsync(FakeGroup.OwnerId, TaskText);
        _sandbox.AdvanceTime(age);

        await CheckAsync();
        int firstCount = _sandbox.Group.SentCount;
        _sandbox.AdvanceTime(AnswerPause);
        await CheckAsync();

        Assert.Equal(0, firstCount);
        Assert.Equal(expectedCount, _sandbox.Group.SentCount);
    }

    [Theory(DisplayName = "Чужа задача, повідомлення агента і звичайні слова — не задача власника")]
    [InlineData(FakeGroup.ColleagueId, TaskText)]
    [InlineData(FakeGroup.OwnerId, "🤖 #task Полагодити вхід")]
    [InlineData(FakeGroup.OwnerId, "Полагодити вхід")]
    public async Task Check_WhenMessageIsNotOwnTask(long authorId, string text)
    {
        await PublishAsync(authorId, text);

        await WaitAndCheckAsync();

        Assert.Equal(0, _sandbox.Group.SentCount);
    }

    [Theory(DisplayName = "Відповідь будь-чийого агента чи іншої людини знімає питання, а звичайна відповідь автора — ні")]
    [InlineData(FakeGroup.OwnerId, "🤖 Беру", 0)]
    [InlineData(FakeGroup.ColleagueId, "🤖 Беру", 0)]
    [InlineData(FakeGroup.ColleagueId, ReplyText, 0)]
    [InlineData(FakeGroup.OwnerId, ReplyText, 1)]
    public async Task Check_WhenReplied(long authorId, string text, int expectedCount)
    {
        GroupMessage task = await PublishAsync(FakeGroup.OwnerId, TaskText);
        await PublishReplyAsync(authorId, text, task.Id);

        await WaitAndCheckAsync();

        Assert.Equal(expectedCount, _sandbox.Group.SentCount);
    }

    [Fact(DisplayName = "Після перезапуску процес упізнає своє повідомлення в історії й удруге не пише")]
    public async Task Check_WhenRestarted()
    {
        await PublishAsync(FakeGroup.OwnerId, TaskText);
        await WaitAndCheckAsync();

        _sandbox.ReopenServices();
        await _sandbox.ReadMissedAsync(_token);
        await WaitAndCheckAsync();

        Assert.Equal(1, _sandbox.Group.SentCount);
    }

    [Fact(DisplayName = "Невдале надсилання не повторюється, лишає один запис у журналі й не заважає іншій групі")]
    public async Task Check_WhenSendingFails()
    {
        const int groupCount = 2;
        _sandbox.SetProjects(FakeGroup.GroupId, FakeGroup.OtherGroupId);
        await _sandbox.ReadMissedAsync(_token);
        await PublishAsync(FakeGroup.OwnerId, TaskText);
        GroupMessage otherTask = _sandbox.Group.AddToOtherGroup(FakeGroup.OwnerId, TaskText);
        await _sandbox.PublishAsync(otherTask);
        _sandbox.Group.SendFailure = new DomainException(ErrorCode.TelegramFailed, "unknown");

        await WaitAndCheckAsync();
        _sandbox.Group.SendFailure = null;
        await WaitAndCheckAsync();

        Assert.Equal(groupCount, _sandbox.Group.SendAttemptCount);
        Assert.Equal([LogLevel.Warning, LogLevel.Warning], _sandbox.Log.Levels);
    }

    [Fact(DisplayName = "Відповідь, що з'явилася, доки повідомлення чекало в черзі групи, скасовує його")]
    public async Task Check_WhenAnswerComesInQueue()
    {
        GroupMessage task = await PublishAsync(FakeGroup.OwnerId, TaskText);
        await CheckAsync();
        _sandbox.AdvanceTime(AnswerPause);
        IAgentMessenger messenger = _sandbox.GetService<IAgentMessenger>();
        IGroupHistory history = _sandbox.GetService<IGroupHistory>();
        OutgoingMessage earlier = new() { GroupId = FakeGroup.GroupId, Text = ReplyText };
        Task check = Task.CompletedTask;
        bool wasWaiting = false;

        await messenger.SendNoticeAsync(earlier, AnswerWhileWaiting, _token);
        await check;

        Assert.True(wasWaiting);
        Assert.Equal(0, _sandbox.Group.SendAttemptCount);

        bool AnswerWhileWaiting()
        {
            check = CheckAsync().AsTask();
            wasWaiting = check.IsCompleted is false;
            GroupMessage answer = _sandbox.Group.AddReply(FakeGroup.ColleagueId, ReplyText, task.Id);
            history.AddAsync(answer, _token).AsTask().GetAwaiter().GetResult();
            return false;
        }
    }

    [Fact(DisplayName = "Без зв'язку нічого не надсилається, а після відновлення відлік 5 хвилин починається знову")]
    public async Task Check_WhenDisconnected()
    {
        await PublishAsync(FakeGroup.OwnerId, TaskText);
        await CheckAsync();
        _sandbox.SetConnected(false);
        await WaitAndCheckAsync();
        await _sandbox.RestoreConnectionAsync(_token);

        await CheckAsync();
        int earlyCount = _sandbox.Group.SendAttemptCount;
        await WaitAndCheckAsync();

        Assert.Equal(0, earlyCount);
        Assert.Equal(1, _sandbox.Group.SentCount);
    }

    [Fact(DisplayName = "Повідомлення не будить чатів власника й не з'являється в їхніх скриньках")]
    public async Task Notice_WhenOwnChatIsOpen()
    {
        await _sandbox.SetOrchestratorAsync(Chat, _token);
        await PublishAsync(FakeGroup.OwnerId, TaskText);
        await _sandbox.OpenChatAsync(Chat, _token);
        await WaitAndCheckAsync();
        IReadOnlyList<GroupMessage> history =
            await _sandbox.GetService<IGroupHistory>().GetMessagesAsync(FakeGroup.GroupId, _token);

        await _sandbox.PublishAsync(history[^1]);
        await _sandbox.SendSignalsAsync(_token);
        IReadOnlyList<InboxMessage> received = await _sandbox.OpenChatAsync(Chat, _token);

        Assert.True(AgentMark.IsMarked(history[^1].Text));
        Assert.Empty(_sandbox.Messenger.Sent);
        Assert.Empty(received);
    }

    [Fact(DisplayName = "Таке саме повідомлення з комп'ютера колеги не будить чатів інших учасників")]
    public async Task Notice_WhenItIsForeign()
    {
        await _sandbox.SetOrchestratorAsync(Chat, _token);
        GroupMessage task = await PublishAsync(FakeGroup.ColleagueId, TaskText);
        await _sandbox.OpenChatAsync(Chat, _token);

        await PublishReplyAsync(FakeGroup.ColleagueId, "🤖 ⏳ Задачу ще ніхто не взяв", task.Id);
        await _sandbox.SendSignalsAsync(_token);
        IReadOnlyList<InboxMessage> received = await _sandbox.OpenChatAsync(Chat, _token);

        Assert.Empty(_sandbox.Messenger.Sent);
        Assert.Empty(received);
    }

    private ValueTask CheckAsync()
    {
        return _sandbox.GetService<IUnansweredTaskWatcher>().CheckTasksAsync(_token);
    }

    // Перший прохід знайомить процес із задачею, другий — уже після паузи.
    private async ValueTask WaitAndCheckAsync()
    {
        await CheckAsync();
        _sandbox.AdvanceTime(AnswerPause);
        await CheckAsync();
    }

    private ValueTask<GroupMessage> PublishAsync(long authorId, string text)
    {
        return PublishReplyAsync(authorId, text, null);
    }

    private ValueTask<GroupMessage> PublishReplyAsync(long authorId, string text, long? replyToId)
    {
        GroupMessage message = _sandbox.Group.AddReply(authorId, text, replyToId);
        return _sandbox.PublishAsync(message);
    }
}
