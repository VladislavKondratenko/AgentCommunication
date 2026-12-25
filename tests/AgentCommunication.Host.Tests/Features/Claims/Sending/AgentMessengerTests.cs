using AgentCommunication.Domain.Claims;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Features.Claims.Sending;
using AgentCommunication.Host.Tests.Features.Claims.Mocks;
using AgentCommunication.Protocol.Agents;
using Microsoft.Extensions.Logging;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Claims.Sending;

public sealed class AgentMessengerTests : IDisposable
{
    private const string Chat = "chat-1";
    private const string Zone = "src/Claims";

    private readonly HostSandbox _sandbox = new();
    private readonly CancellationToken _token = CancellationToken.None;

    [Fact(DisplayName = "Пошкоджений файл надісланого зупиняє подання до того, як щось потрапить у групу")]
    public async Task Send_WhenStateIsBroken()
    {
        string path = Path.Combine(_sandbox.DataFolder, SentMessagesState.FileName);
        await File.WriteAllTextAsync(path, "{ broken");

        DomainException exception = await Assert.ThrowsAsync<DomainException>(
            () => _sandbox.SubmitAsync(Chat, Zone, _token).AsTask());

        Assert.Equal(ErrorCode.Internal, exception.Code);
        Assert.Equal(0, _sandbox.Group.SentCount);
    }

    [Fact(DisplayName = "Збій запису після надсилання: заявку подано, запис у журналі, відповідь на неї доходить чатові")]
    public async Task Send_WhenWritingFails()
    {
        await _sandbox.ReadMissedAsync(_token);
        _sandbox.CreateWriteObstacle(SentMessagesState.FileName);

        SubmitClaimResult claim = await _sandbox.SubmitAsync(Chat, Zone, _token);
        GroupMessage reply = _sandbox.Group.AddReply(FakeGroup.ColleagueId, "Чи жива?", claim.ClaimId);
        await _sandbox.PublishAsync(reply, _token);
        IReadOnlyList<InboxMessage> received = await _sandbox.ReadAsync(Chat, _token);

        InboxMessage message = Assert.Single(received);
        Assert.Equal(reply, message.Message);
        Assert.True(claim.AreOverlapsKnown);
        Assert.Contains(LogLevel.Error, _sandbox.Log.Levels);
    }

    [Fact(DisplayName = "Незаписане зберігається разом із наступним повідомленням і переживає перезапуск")]
    public async Task Send_WhenWritingRecovers()
    {
        string blockedPath = _sandbox.CreateWriteObstacle(SentMessagesState.FileName);
        SubmitClaimResult first = await _sandbox.SubmitAsync(Chat, Zone, _token);
        Directory.Delete(blockedPath);
        SubmitClaimResult second = await _sandbox.SubmitAsync(Chat, Zone, _token);
        AgentSession session = HostSandbox.BuildSession(Chat);

        _sandbox.ReopenServices();
        await _sandbox.ReadMissedAsync(_token);
        IReadOnlyList<Claim> claims = await _sandbox.Agents.GetOwnClaimsAsync(session, _token);

        IEnumerable<long> claimIds = claims.Select(x => x.Id);
        Assert.Equal([first.ClaimId, second.ClaimId], claimIds);
    }

    public void Dispose()
    {
        _sandbox.Dispose();
    }
}
