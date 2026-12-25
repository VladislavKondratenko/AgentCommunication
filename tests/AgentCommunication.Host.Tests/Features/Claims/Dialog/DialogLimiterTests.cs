using AgentCommunication.Domain.Claims;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Claims.History;
using AgentCommunication.Host.Resources;
using AgentCommunication.Host.Tests.Features.Claims.Mocks;
using AgentCommunication.Host.Tests.Features.Delivery.Mocks;
using AgentCommunication.Protocol.Agents;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Claims.Dialog;

public sealed class DialogLimiterTests : IAsyncLifetime
{
    private const string First = "chat-1";
    private const string Second = "chat-2";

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

    [Fact(DisplayName = "Шоста відповідь чату в темі відхиляється й після перезапуску, і в групу нічого не йде")]
    public async Task Send_WhenLimitIsReached()
    {
        string expected = Texts.Format(Texts.Claims_DialogFinished, DialogLimits.MaximumReplies);
        GroupMessage claim = _sandbox.AddColleagueClaim("src");
        await _sandbox.PublishAsync(claim);
        await SendRepliesAsync(First, claim.Id, DialogLimits.MaximumReplies);
        _sandbox.ReopenServices();

        DomainException exception = await Assert.ThrowsAsync<DomainException>(
            () => _sandbox.SendReplyAsync(First, claim.Id).AsTask());

        Assert.Equal(ErrorCode.DialogFinished, exception.Code);
        Assert.Equal(expected, exception.Message);
        Assert.Equal(DialogLimits.MaximumReplies, _sandbox.Group.SentCount);
    }

    [Fact(DisplayName = "Другий чат того самого власника має власний лік, інша тема — теж")]
    public async Task Send_WhenChatOrTopicDiffers()
    {
        const int expected = DialogLimits.MaximumReplies + 2;
        GroupMessage claim = _sandbox.AddColleagueClaim("src");
        GroupMessage otherClaim = _sandbox.AddColleagueClaim("docs");
        await _sandbox.PublishAsync(claim);
        await _sandbox.PublishAsync(otherClaim);
        await SendRepliesAsync(First, claim.Id, DialogLimits.MaximumReplies);

        await _sandbox.SendReplyAsync(Second, claim.Id);
        await _sandbox.SendReplyAsync(First, otherClaim.Id);

        Assert.Equal(expected, _sandbox.Group.SentCount);
    }

    [Fact(DisplayName = "Людське повідомлення в темі починає лік знову, а відповідь самій людині межі не має")]
    public async Task Send_WhenPersonWrites()
    {
        const int expected = DialogLimits.MaximumReplies + 2;
        GroupMessage claim = _sandbox.AddColleagueClaim("src");
        await _sandbox.PublishAsync(claim);
        await SendRepliesAsync(First, claim.Id, DialogLimits.MaximumReplies);
        GroupMessage person = _sandbox.Group.AddReply(FakeGroup.ColleagueId, "Продовжуйте", claim.Id);
        await _sandbox.PublishAsync(person);

        await _sandbox.SendReplyAsync(First, claim.Id);
        await _sandbox.SendReplyAsync(First, person.Id);

        Assert.Equal(expected, _sandbox.Group.SentCount);
    }

    [Fact(DisplayName = "Одночасні відповіді не обходять межі: проходить рівно одна")]
    public async Task Send_WhenRepliesAreConcurrent()
    {
        const int attemptCount = 4;
        const int sentBefore = DialogLimits.MaximumReplies - 1;
        GroupMessage claim = _sandbox.AddColleagueClaim("src");
        await _sandbox.PublishAsync(claim);
        await SendRepliesAsync(First, claim.Id, sentBefore);
        _sandbox.Group.AfterPublished = _ => { };
        ReplyRequest request = new()
        {
            Session = HostSandbox.BuildSession(First),
            MessageId = claim.Id,
            Text = "Останнє",
        };

        IEnumerable<Task> sending = Enumerable
            .Range(0, attemptCount)
            .Select(_ => Task.Run(() => _sandbox.Agents.SendReplyAsync(request, _token).AsTask()));
        Task[] attempts = [.. sending];
        await Assert.ThrowsAsync<DomainException>(() => Task.WhenAll(attempts));

        int succeededCount = attempts.Count(x => x.IsCompletedSuccessfully);
        Assert.Equal(1, succeededCount);
        Assert.Equal(DialogLimits.MaximumReplies, _sandbox.Group.SentCount);
    }

    [Fact(DisplayName = "Вичерпана тема не заважає закрити заявку")]
    public async Task Close_WhenLimitIsReached()
    {
        SubmitClaimResult claim = await _sandbox.SubmitAsync(First, "src", _token);
        await SendRepliesAsync(First, claim.ClaimId, DialogLimits.MaximumReplies);
        CloseClaimRequest request = new()
        {
            Session = HostSandbox.BuildSession(First),
            ClaimId = claim.ClaimId,
            Kind = ClaimClosingKind.Done,
        };

        await _sandbox.Agents.CloseClaimAsync(request, _token);
        IReadOnlyList<Claim> own = await _sandbox.Agents.GetOwnClaimsAsync(request.Session, _token);

        Assert.Empty(own);
    }

    [Fact(DisplayName = "Кожен чат бачить власний лік на мить читання; для людського повідомлення лік — 0")]
    public async Task Read_ShowsOwnCount()
    {
        SubmitClaimResult claim = await _sandbox.SubmitAsync(First, "src", _token);
        GroupMessage question = await _sandbox.SendReplyAsync(Second, claim.ClaimId);
        GroupMessage answer = await _sandbox.SendReplyAsync(First, question.Id);
        // Лист уже у скриньці, а лік першого чату ще зростає.
        await _sandbox.SendReplyAsync(First, answer.Id);
        GroupMessage person = _sandbox.Group.AddReply(FakeGroup.ColleagueId, "Читаю", claim.ClaimId);

        IReadOnlyList<InboxMessage> first = await _sandbox.OpenChatAsync(First, _token);
        IReadOnlyList<InboxMessage> second = await _sandbox.OpenChatAsync(Second, _token);
        await _sandbox.PublishAsync(person);
        IReadOnlyList<InboxMessage> fromPerson = await _sandbox.OpenChatAsync(First, _token);

        int[] counts = [Assert.Single(first).OwnReplyCount, Assert.Single(second).OwnReplyCount];
        InboxMessage personMessage = Assert.Single(fromPerson);
        Assert.Equal([2, 1], counts);
        Assert.Equal(0, personMessage.OwnReplyCount);
    }

    [Fact(DisplayName = "Історії в пам'яті ще немає: лист читається, лік — 0")]
    public async Task Read_WhenHistoryIsNotLoaded()
    {
        SubmitClaimResult claim = await _sandbox.SubmitAsync(First, "src", _token);
        await _sandbox.SendReplyAsync(First, claim.ClaimId);
        await _sandbox.SendReplyAsync(Second, claim.ClaimId);
        _sandbox.GetService<IGroupHistory>().Reset();

        IReadOnlyList<InboxMessage> received = await _sandbox.OpenChatAsync(First, _token);

        InboxMessage message = Assert.Single(received);
        Assert.Equal(0, message.OwnReplyCount);
    }

    private async ValueTask SendRepliesAsync(string sessionId, long targetId, int count)
    {
        for (int index = 0; index < count; index++)
        {
            await _sandbox.SendReplyAsync(sessionId, targetId);
        }
    }
}
