using AgentCommunication.Domain.Claims;
using AgentCommunication.Domain.Connection;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Host.Tests.Features.Claims.Mocks;
using AgentCommunication.Protocol.Agents;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Claims;

public sealed class OwnClaimsTests : IDisposable
{
    private const string FirstChat = "chat-1";
    private const string SecondChat = "chat-2";

    private readonly HostSandbox _sandbox = new();
    private readonly CancellationToken _token = CancellationToken.None;

    [Fact(DisplayName = "Лише чинні заявки саме цього чату і без звернень до групи")]
    public async Task GetOwnClaims_WhenGroupHasOthers()
    {
        await _sandbox.ReadMissedAsync(_token);
        _sandbox.AddColleagueClaim("docs");
        SubmitClaimResult closed = await _sandbox.SubmitAsync(FirstChat, "src/Closed", _token);
        SubmitClaimResult active = await _sandbox.SubmitAsync(FirstChat, "src/Active", _token);
        await _sandbox.SubmitAsync(SecondChat, "src/Other", _token);
        CloseClaimRequest closing = new()
        {
            Session = HostSandbox.BuildSession(FirstChat),
            ClaimId = closed.ClaimId,
            Kind = ClaimClosingKind.Done,
        };
        await _sandbox.Agents.CloseClaimAsync(closing, _token);
        int expectedReadCount = _sandbox.Group.ReadCount;

        IReadOnlyList<Claim> claims = await GetOwnClaimsAsync(FirstChat);

        Claim claim = Assert.Single(claims);
        Assert.Equal(active.ClaimId, claim.Id);
        Assert.Equal(expectedReadCount, _sandbox.Group.ReadCount);
    }

    [Fact(DisplayName = "Історію прочитано, а заявок у чату немає: порожній список")]
    public async Task GetOwnClaims_WhenChatHasNone()
    {
        await _sandbox.ReadMissedAsync(_token);
        await _sandbox.SubmitAsync(SecondChat, "src", _token);

        IReadOnlyList<Claim> claims = await GetOwnClaimsAsync(FirstChat);

        Assert.Empty(claims);
    }

    [Fact(DisplayName = "Після перезапуску, доки історію не прочитано, — помилка, а не порожній список")]
    public async Task GetOwnClaims_WhenHistoryIsNotRead()
    {
        await _sandbox.ReadMissedAsync(_token);
        SubmitClaimResult submitted = await _sandbox.SubmitAsync(FirstChat, "src", _token);
        _sandbox.ReopenServices();

        DomainException exception = await Assert.ThrowsAsync<DomainException>(() => GetOwnClaimsAsync(FirstChat).AsTask());
        await _sandbox.ReadMissedAsync(_token);
        IReadOnlyList<Claim> claims = await GetOwnClaimsAsync(FirstChat);

        Claim claim = Assert.Single(claims);
        Assert.Equal(ErrorCode.NotConnected, exception.Code);
        Assert.Equal(submitted.ClaimId, claim.Id);
    }

    [Fact(DisplayName = "Під час з'єднання — помилка одразу, без очікування")]
    public async Task GetOwnClaims_WhenConnecting()
    {
        await _sandbox.ReadMissedAsync(_token);
        _sandbox.SetState(ConnectionState.Connecting);
        DateTimeOffset expectedTime = _sandbox.Clock.GetUtcNow();

        DomainException exception = await Assert.ThrowsAsync<DomainException>(() => GetOwnClaimsAsync(FirstChat).AsTask());

        Assert.Equal(ErrorCode.NotConnected, exception.Code);
        Assert.Equal(expectedTime, _sandbox.Clock.GetUtcNow());
    }

    public void Dispose()
    {
        _sandbox.Dispose();
    }

    private ValueTask<IReadOnlyList<Claim>> GetOwnClaimsAsync(string sessionId)
    {
        AgentSession session = HostSandbox.BuildSession(sessionId);
        return _sandbox.Agents.GetOwnClaimsAsync(session, _token);
    }
}
