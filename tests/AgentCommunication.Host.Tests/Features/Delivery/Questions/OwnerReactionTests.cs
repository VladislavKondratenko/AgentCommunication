using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Claims.Sending;
using AgentCommunication.Host.Tests.Features.Claims.Mocks;
using AgentCommunication.Host.Tests.Features.Delivery.Mocks;
using AgentCommunication.Protocol.Agents;
using AgentCommunication.Telegram;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Delivery.Questions;

public sealed class OwnerReactionTests : IAsyncLifetime
{
    private const string Chat = "chat";
    private const string Orchestrator = "main";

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

    [Theory(DisplayName = "Реакція власника будить чат, що питав, і приходить йому разом із запитанням")]
    [InlineData(OwnerReaction.Yes)]
    [InlineData(OwnerReaction.No)]
    public async Task Check_WhenOwnerReacted(OwnerReaction reaction)
    {
        await _sandbox.SetOrchestratorAsync(Orchestrator, _token);
        GroupMessage question = await SendQuestionAsync();
        _sandbox.Group.OwnerReactions[question.Id] = reaction;

        await _sandbox.CheckQuestionsAsync(_token);
        await _sandbox.SendSignalsAsync(_token);
        IReadOnlyList<InboxMessage> foreign = await _sandbox.OpenChatAsync(Orchestrator, _token);
        IReadOnlyList<InboxMessage> received = await _sandbox.OpenChatAsync(Chat, _token);

        SentSignal signal = Assert.Single(_sandbox.Messenger.Sent);
        InboxMessage message = Assert.Single(received);
        Assert.Equal(Chat, signal.Address);
        Assert.Empty(foreign);
        Assert.Equal(InboxMessageKind.OwnerReaction, message.Kind);
        Assert.Equal(reaction, message.Reaction);
        Assert.Equal(question, message.Message);
        Assert.True(message.IsFromOwner);
    }

    [Fact(DisplayName = "Чат, що питав, зник: відповідь отримує оркестратор")]
    public async Task Check_WhenChatIsClosed()
    {
        GroupMessage question = await SendQuestionAsync();
        await _sandbox.SetOrchestratorAsync(Orchestrator, _token);
        await _sandbox.CloseChatAsync(Chat, _token);
        TimeSpan silence = TimeSpan.FromHours(1);
        _sandbox.AdvanceTime(silence);
        _sandbox.Group.OwnerReactions[question.Id] = OwnerReaction.Yes;

        await _sandbox.CheckQuestionsAsync(_token);
        IReadOnlyList<InboxMessage> received = await _sandbox.OpenChatAsync(Orchestrator, _token);

        InboxMessage message = Assert.Single(received);
        Assert.Equal(OwnerReaction.Yes, message.Reaction);
    }

    [Fact(DisplayName = "Перша реакція остаточна: після неї, зокрема після перезапуску, Telegram більше не питаємо")]
    public async Task Check_WhenReactionIsChanged()
    {
        GroupMessage question = await SendQuestionAsync();
        _sandbox.Group.OwnerReactions[question.Id] = OwnerReaction.Yes;
        await _sandbox.CheckQuestionsAsync(_token);
        await _sandbox.OpenChatAsync(Chat, _token);
        _sandbox.Group.OwnerReactions[question.Id] = OwnerReaction.No;

        await _sandbox.CheckQuestionsAsync(_token);
        _sandbox.ReopenServices();
        await _sandbox.ReadMissedAsync(_token);
        await _sandbox.CheckQuestionsAsync(_token);
        IReadOnlyList<InboxMessage> received = await _sandbox.OpenChatAsync(Chat, _token);

        Assert.Single(_sandbox.Group.ReactionQueries);
        Assert.Empty(received);
    }

    [Fact(DisplayName = "Позначку не записано, процес перезапущено: непрочитаний лист не подвоюється")]
    public async Task Check_WhenMarkIsNotWritten()
    {
        const int expectedQueryCount = 2;
        GroupMessage question = await SendQuestionAsync();
        _sandbox.Group.OwnerReactions[question.Id] = OwnerReaction.Yes;
        string obstacle = _sandbox.CreateWriteObstacle(SentMessagesState.FileName);
        await _sandbox.CheckQuestionsAsync(_token);
        Directory.Delete(obstacle);

        _sandbox.ReopenServices();
        await _sandbox.ReadMissedAsync(_token);
        await _sandbox.CheckQuestionsAsync(_token);
        IReadOnlyList<InboxMessage> received = await _sandbox.OpenChatAsync(Chat, _token);

        Assert.Equal(expectedQueryCount, _sandbox.Group.ReactionQueries.Count);
        Assert.Single(received);
    }

    [Fact(DisplayName = "Позначку не записано, але процес живий: прочитана відповідь удруге не приходить")]
    public async Task Check_WhenDiskKeepsFailing()
    {
        GroupMessage question = await SendQuestionAsync();
        _sandbox.Group.OwnerReactions[question.Id] = OwnerReaction.Yes;
        _sandbox.CreateWriteObstacle(SentMessagesState.FileName);
        await _sandbox.CheckQuestionsAsync(_token);
        await _sandbox.OpenChatAsync(Chat, _token);
        TimeSpan longPause = TimeSpan.FromMinutes(10);
        _sandbox.AdvanceTime(longPause);

        await _sandbox.CheckQuestionsAsync(_token);
        IReadOnlyList<InboxMessage> received = await _sandbox.OpenChatAsync(Chat, _token);

        Assert.Empty(received);
    }

    [Theory(DisplayName = "Непрочитана відповідь переживає перечитування історії й зміну запитання, а видалення прибирає її")]
    [InlineData(false, 1)]
    [InlineData(true, 0)]
    public async Task Read_WhenHistoryIsReread(bool isDeleted, int expectedCount)
    {
        GroupMessage question = await SendQuestionAsync();
        _sandbox.Group.OwnerReactions[question.Id] = OwnerReaction.Yes;
        await _sandbox.CheckQuestionsAsync(_token);
        _sandbox.Group.AddMessage(FakeGroup.ColleagueId, "🤖 щось новіше");
        GroupMessage edited = question with { Text = "🤖 інше", EditedAt = _sandbox.Clock.GetUtcNow() };
        UpdateQuestion(edited, isDeleted);

        await _sandbox.RestoreConnectionAsync(_token);
        IReadOnlyList<InboxMessage> received = await _sandbox.OpenChatAsync(Chat, _token);

        IEnumerable<GroupMessage> messages = received.Select(x => x.Message);
        IEnumerable<GroupMessage> expected = Enumerable.Repeat(question, expectedCount);
        Assert.Equal(expected, messages);
    }

    [Fact(DisplayName = "Подія видалення запитання прибирає непрочитану відповідь")]
    public async Task Read_WhenQuestionIsDeleted()
    {
        GroupMessage question = await SendQuestionAsync();
        _sandbox.Group.OwnerReactions[question.Id] = OwnerReaction.Yes;
        await _sandbox.CheckQuestionsAsync(_token);

        await _sandbox.PublishAsync(GroupEventKind.Deleted, question, _token);
        IReadOnlyList<InboxMessage> received = await _sandbox.OpenChatAsync(Chat, _token);

        Assert.Empty(received);
    }

    private void UpdateQuestion(GroupMessage edited, bool isDeleted)
    {
        if (isDeleted)
        {
            _sandbox.Group.Delete(edited);
            return;
        }

        _sandbox.Group.ReplaceMessage(edited);
    }

    private async ValueTask<GroupMessage> SendQuestionAsync()
    {
        GroupMessage target = _sandbox.Group.AddMessage(FakeGroup.ColleagueId, "Хто візьме вхід?");
        return await _sandbox.SendQuestionAsync(Chat, target.Id);
    }
}
