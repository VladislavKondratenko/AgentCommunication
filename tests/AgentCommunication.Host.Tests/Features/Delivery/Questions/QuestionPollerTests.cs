using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Claims.Sending;
using AgentCommunication.Host.Tests.Features.Claims.Mocks;
using AgentCommunication.Host.Tests.Features.Delivery.Mocks;
using AgentCommunication.Protocol.Agents;
using AgentCommunication.Telegram;
using Microsoft.Extensions.Logging;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Delivery.Questions;

public sealed class QuestionPollerTests : IAsyncLifetime
{
    private const string Chat = "chat";

    private readonly HostSandbox _sandbox = new();
    private readonly CancellationToken _token = CancellationToken.None;

    public async Task InitializeAsync()
    {
        _sandbox.SetProjects(FakeGroup.GroupId, FakeGroup.OtherGroupId);
        await _sandbox.ReadMissedAsync(_token);
    }

    public Task DisposeAsync()
    {
        _sandbox.Dispose();
        return Task.CompletedTask;
    }

    [Fact(DisplayName = "Звичайна відповідь запитанням не є: до Telegram не звертаємося")]
    public async Task Check_WhenThereAreNoQuestions()
    {
        GroupMessage target = _sandbox.Group.AddMessage(FakeGroup.ColleagueId, "Питання");
        await _sandbox.SendReplyAsync(Chat, target.Id);

        await _sandbox.CheckQuestionsAsync(_token);

        Assert.Empty(_sandbox.Group.ReactionQueries);
    }

    [Fact(DisplayName = "Без з'єднання до Telegram не звертаємося")]
    public async Task Check_WhenDisconnected()
    {
        await SendQuestionAsync();
        _sandbox.SetConnected(false);

        await _sandbox.CheckQuestionsAsync(_token);

        Assert.Empty(_sandbox.Group.ReactionQueries);
    }

    [Fact(DisplayName = "Кілька запитань групи — один запит")]
    public async Task Check_WhenThereAreSeveralQuestions()
    {
        GroupMessage first = await SendQuestionAsync();
        GroupMessage second = await SendQuestionAsync();

        await _sandbox.CheckQuestionsAsync(_token);

        ReactionQuery query = Assert.Single(_sandbox.Group.ReactionQueries);
        Assert.Equal(FakeGroup.GroupId, query.GroupId);
        Assert.Equal([first.Id, second.Id], query.MessageIds);
    }

    [Theory(DisplayName = "Рівно три доби запитання ще відкрите, на секунду довше — вже ні")]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    public async Task Check_WhenQuestionIsOld(int extraSeconds, int expectedQueryCount)
    {
        TimeSpan age = TimeSpan.FromDays(3) + TimeSpan.FromSeconds(extraSeconds);
        await SendQuestionAsync();
        _sandbox.AdvanceTime(age);

        await _sandbox.CheckQuestionsAsync(_token);

        Assert.Equal(expectedQueryCount, _sandbox.Group.ReactionQueries.Count);
    }

    [Fact(DisplayName = "Видалене запитання більше не перевіряється")]
    public async Task Check_WhenQuestionIsDeleted()
    {
        GroupMessage question = await SendQuestionAsync();
        await _sandbox.PublishAsync(GroupEventKind.Deleted, question, _token);

        await _sandbox.CheckQuestionsAsync(_token);

        Assert.Empty(_sandbox.Group.ReactionQueries);
    }

    [Fact(DisplayName = "Збій однієї групи: інша отримує відповідь, повтор — після паузи, у журналі один запис")]
    public async Task Check_WhenGroupFails()
    {
        const int expectedQueryCount = 2;
        GroupMessage question = await SendQuestionAsync();
        await SendToOtherGroupAsync();
        _sandbox.Group.OwnerReactions[question.Id] = OwnerReaction.Yes;
        _sandbox.Group.FailingGroupId = FakeGroup.OtherGroupId;

        await _sandbox.CheckQuestionsAsync(_token);
        await _sandbox.CheckQuestionsAsync(_token);
        int countBeforePause = CountOtherQueries();
        TimeSpan pause = TimeSpan.FromSeconds(5);
        _sandbox.AdvanceTime(pause);
        await _sandbox.CheckQuestionsAsync(_token);
        IReadOnlyList<InboxMessage> received = await _sandbox.OpenChatAsync(Chat, _token);

        int countAfterPause = CountOtherQueries();
        Assert.Single(received);
        Assert.Equal(1, countBeforePause);
        Assert.Equal(expectedQueryCount, countAfterPause);
        Assert.Equal([LogLevel.Error], _sandbox.Log.Levels);
    }

    private int CountOtherQueries()
    {
        return _sandbox.Group.ReactionQueries.Count(x => x.GroupId == FakeGroup.OtherGroupId);
    }

    private async ValueTask<GroupMessage> SendQuestionAsync()
    {
        GroupMessage target = _sandbox.Group.AddMessage(FakeGroup.ColleagueId, "Хто візьме вхід?");
        return await _sandbox.SendQuestionAsync(Chat, target.Id);
    }

    private async ValueTask SendToOtherGroupAsync()
    {
        GroupMessage question = _sandbox.Group.AddToOtherGroup(FakeGroup.OwnerId, "🤖 Брати?");
        await _sandbox.PublishAsync(question);
        SentMessage sent = new()
        {
            Chat = new() { SessionId = Chat, GroupId = FakeGroup.OtherGroupId },
            MessageId = question.Id,
            Kind = SentMessageKind.Reply,
            SentAt = question.SentAt,
            IsQuestion = true,
        };
        await _sandbox.GetService<ISentMessageLog>().AddAsync(sent, _token);
    }
}
