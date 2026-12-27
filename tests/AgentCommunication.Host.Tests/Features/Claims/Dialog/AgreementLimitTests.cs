using AgentCommunication.Domain.Errors;
using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Resources;
using AgentCommunication.Host.Tests.Features.Claims.Mocks;
using AgentCommunication.Host.Tests.Features.Delivery.Mocks;
using AgentCommunication.Protocol.Agents;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Claims.Dialog;

public sealed class AgreementLimitTests : IAsyncLifetime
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

    [Fact(DisplayName = "Підтвердження проходить після вичерпаної межі відповідей")]
    public async Task Send_WhenRepliesAreFinished()
    {
        const int expected = DialogLimits.MaximumReplies + 1;
        GroupMessage claim = _sandbox.AddColleagueClaim("src");
        await _sandbox.PublishAsync(claim);
        await SendRepliesAsync(claim.Id, DialogLimits.MaximumReplies);

        await _sandbox.SendAgreementAsync(Chat, claim.Id);

        Assert.Equal(expected, _sandbox.Group.SentCount);
    }

    [Fact(DisplayName = "Підтвердження не входить у лік відповідей і не забирає звичайної відповіді")]
    public async Task Send_WhenAgreementComesFirst()
    {
        const int noReplies = 0;
        const int expected = DialogLimits.MaximumReplies + 3;
        SubmitClaimResult claim = await _sandbox.SubmitAsync(Chat, "src", _token);
        GroupMessage question = await _sandbox.SendReplyAsync("chat-2", claim.ClaimId);
        await _sandbox.SendAgreementAsync(Chat, question.Id);

        IReadOnlyList<InboxMessage> received = await _sandbox.OpenChatAsync(Chat, _token);
        await SendRepliesAsync(question.Id, DialogLimits.MaximumReplies);

        InboxMessage message = Assert.Single(received);
        Assert.Equal(noReplies, message.OwnReplyCount);
        Assert.Equal(expected, _sandbox.Group.SentCount);
    }

    [Fact(DisplayName = "Друге підтвердження в темі відхиляється й після перезапуску, і в групу нічого не йде")]
    public async Task Send_WhenAgreementIsRepeated()
    {
        const int expectedSentCount = 1;
        string expected = Texts.Claims_AgreementAlreadySent;
        GroupMessage claim = _sandbox.AddColleagueClaim("src");
        await _sandbox.PublishAsync(claim);
        await _sandbox.SendAgreementAsync(Chat, claim.Id);
        _sandbox.ReopenServices();

        DomainException exception = await Assert.ThrowsAsync<DomainException>(
            () => _sandbox.SendAgreementAsync(Chat, claim.Id).AsTask());

        Assert.Equal(ErrorCode.DialogFinished, exception.Code);
        Assert.Equal(expected, exception.Message);
        Assert.Equal(expectedSentCount, _sandbox.Group.SentCount);
    }

    [Fact(DisplayName = "Людське повідомлення в темі знову дозволяє підтвердження")]
    public async Task Send_WhenPersonWrites()
    {
        const int expected = 2;
        GroupMessage claim = _sandbox.AddColleagueClaim("src");
        await _sandbox.PublishAsync(claim);
        await _sandbox.SendAgreementAsync(Chat, claim.Id);
        GroupMessage person = _sandbox.Group.AddReply(FakeGroup.ColleagueId, "Межа інша", claim.Id);
        await _sandbox.PublishAsync(person);

        await _sandbox.SendAgreementAsync(Chat, claim.Id);

        Assert.Equal(expected, _sandbox.Group.SentCount);
    }

    private async ValueTask SendRepliesAsync(long targetId, int count)
    {
        for (int index = 0; index < count; index++)
        {
            await _sandbox.SendReplyAsync(Chat, targetId);
        }
    }
}
