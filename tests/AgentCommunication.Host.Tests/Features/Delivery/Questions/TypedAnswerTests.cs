using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Tests.Features.Claims.Mocks;
using AgentCommunication.Host.Tests.Features.Delivery.Mocks;
using AgentCommunication.Protocol.Agents;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Delivery.Questions;

public sealed class TypedAnswerTests : IAsyncLifetime
{
    private const string Chat = "chat";
    private const string Refusal = "Ні, не треба";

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

    [Fact(DisplayName = "Власник відповів словами: реакція, поставлена до перевірки чи після, вже нічого не означає")]
    public async Task Check_WhenOwnerTyped()
    {
        GroupMessage question = await SendQuestionAsync();
        await AddReplyAsync(FakeGroup.OwnerId, Refusal, question.Id);
        _sandbox.Group.OwnerReactions[question.Id] = OwnerReaction.Yes;

        await _sandbox.CheckQuestionsAsync(_token);
        IReadOnlyList<InboxMessage> received = await _sandbox.OpenChatAsync(Chat, _token);

        InboxMessage message = Assert.Single(received);
        Assert.Equal(Refusal, message.Message.Text);
        Assert.Empty(_sandbox.Group.ReactionQueries);
    }

    [Fact(DisplayName = "Письмова відповідь прийшла, доки тривав запит реакцій: чат отримує лише її")]
    public async Task Check_WhenOwnerTypesDuringRead()
    {
        GroupMessage question = await SendQuestionAsync();
        _sandbox.Group.OwnerReactions[question.Id] = OwnerReaction.Yes;
        _sandbox.Group.DuringReactionRead = () => AddReplyAsync(FakeGroup.OwnerId, Refusal, question.Id);

        await _sandbox.CheckQuestionsAsync(_token);
        IReadOnlyList<InboxMessage> received = await _sandbox.OpenChatAsync(Chat, _token);

        InboxMessage message = Assert.Single(received);
        Assert.Equal(Refusal, message.Message.Text);
    }

    [Theory(DisplayName = "Відповідь колеги чи агента запитання не закриває: на реакцію власника ще чекаємо")]
    [InlineData(FakeGroup.ColleagueId, "Я проти")]
    [InlineData(FakeGroup.OwnerId, "🤖 Уточнюю")]
    public async Task Check_WhenOthersReply(long authorId, string text)
    {
        GroupMessage question = await SendQuestionAsync();
        await AddReplyAsync(authorId, text, question.Id);
        _sandbox.Group.OwnerReactions[question.Id] = OwnerReaction.Yes;

        await _sandbox.CheckQuestionsAsync(_token);
        IReadOnlyList<InboxMessage> received = await _sandbox.OpenChatAsync(Chat, _token);

        Assert.Contains(received, x => x.Reaction is OwnerReaction.Yes);
    }

    private async ValueTask AddReplyAsync(long authorId, string text, long questionId)
    {
        GroupMessage reply = _sandbox.Group.AddReply(authorId, text, questionId);
        await _sandbox.PublishAsync(reply);
    }

    private async ValueTask<GroupMessage> SendQuestionAsync()
    {
        GroupMessage target = _sandbox.Group.AddMessage(FakeGroup.ColleagueId, "Хто візьме вхід?");
        return await _sandbox.SendQuestionAsync(Chat, target.Id);
    }
}
