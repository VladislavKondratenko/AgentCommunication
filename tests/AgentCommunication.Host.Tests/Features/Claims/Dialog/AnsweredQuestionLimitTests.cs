using AgentCommunication.Domain.Errors;
using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Tests.Features.Claims.Mocks;
using AgentCommunication.Host.Tests.Features.Delivery.Mocks;
using AgentCommunication.Protocol.Agents;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Claims.Dialog;

public sealed class AnsweredQuestionLimitTests : IAsyncLifetime
{
    private const string Chat = "chat-1";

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

    [Fact(DisplayName = "П'ята відповідь — запитання, власник відповів реакцією: лік 0, і наступна відповідь проходить")]
    public async Task Send_WhenLastQuestionIsAnswered()
    {
        const int noReplies = 0;
        const int expected = DialogLimits.MaximumReplies + 1;
        GroupMessage question = await FinishWithQuestionAsync();
        _sandbox.Group.OwnerReactions[question.Id] = OwnerReaction.Yes;

        await _sandbox.CheckQuestionsAsync(_token);
        IReadOnlyList<InboxMessage> received = await _sandbox.OpenChatAsync(Chat, _token);
        await _sandbox.SendReplyAsync(Chat, question.Id);

        InboxMessage answer = Assert.Single(received, x => x.Kind is InboxMessageKind.OwnerReaction);
        Assert.Equal(noReplies, answer.OwnReplyCount);
        Assert.Equal(expected, _sandbox.Group.SentCount);
    }

    [Theory(DisplayName = "Запитання без відповіді, навіть закрите за строком, межі не знімає")]
    [InlineData(0)]
    [InlineData(4)]
    public async Task Send_WhenLastQuestionIsNotAnswered(int days)
    {
        GroupMessage question = await FinishWithQuestionAsync();
        TimeSpan age = TimeSpan.FromDays(days);
        _sandbox.AdvanceTime(age);
        await _sandbox.CheckQuestionsAsync(_token);

        DomainException exception = await Assert.ThrowsAsync<DomainException>(
            () => _sandbox.SendReplyAsync(Chat, question.Id).AsTask());

        Assert.Equal(ErrorCode.DialogFinished, exception.Code);
        Assert.Equal(DialogLimits.MaximumReplies, _sandbox.Group.SentCount);
    }

    [Fact(DisplayName = "Відповідь реакцією знову дозволяє й заключне підтвердження")]
    public async Task SendAgreement_WhenQuestionIsAnswered()
    {
        const int expected = 3;
        GroupMessage claim = await AddClaimAsync();
        await _sandbox.SendAgreementAsync(Chat, claim.Id);
        GroupMessage question = await _sandbox.SendQuestionAsync(Chat, claim.Id);
        _sandbox.Group.OwnerReactions[question.Id] = OwnerReaction.No;
        await _sandbox.CheckQuestionsAsync(_token);

        await _sandbox.SendAgreementAsync(Chat, claim.Id);

        Assert.Equal(expected, _sandbox.Group.SentCount);
    }

    private async ValueTask<GroupMessage> FinishWithQuestionAsync()
    {
        const int plainCount = DialogLimits.MaximumReplies - 1;
        GroupMessage claim = await AddClaimAsync();
        for (int index = 0; index < plainCount; index++)
        {
            await _sandbox.SendReplyAsync(Chat, claim.Id);
        }

        return await _sandbox.SendQuestionAsync(Chat, claim.Id);
    }

    private async ValueTask<GroupMessage> AddClaimAsync()
    {
        GroupMessage claim = _sandbox.AddColleagueClaim("src");
        return await _sandbox.PublishAsync(claim);
    }
}
