using AgentCommunication.Domain.Claims;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Tests.Features.Claims.Mocks;
using AgentCommunication.Protocol.Agents;
using AgentCommunication.Telegram;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Claims;

public sealed class ClaimFlowTests : IDisposable
{
    private const string FirstChat = "chat-1";
    private const string SecondChat = "chat-2";
    private const string Zone = "src/Claims";
    private const string NestedZone = "src/Claims/Submit";

    private readonly HostSandbox _sandbox = new();
    private readonly CancellationToken _token = CancellationToken.None;

    [Fact(DisplayName = "Перетин із чужою заявкою не заважає надіслати свою, а лише повертається")]
    public async Task SubmitClaim_WhenColleagueClaimOverlaps()
    {
        GroupMessage colleagueClaim = _sandbox.AddColleagueClaim(Zone);

        SubmitClaimResult result = await _sandbox.SubmitAsync(FirstChat, NestedZone, _token);

        ClaimOverlap overlap = Assert.Single(result.Overlaps);
        Assert.True(result.AreOverlapsKnown);
        Assert.Equal(colleagueClaim.Id, overlap.Other.Id);
        Assert.True(result.ClaimId > colleagueClaim.Id);
    }

    [Fact(DisplayName = "Перетин із заявкою іншого чату того самого власника повертається, із власною — ні")]
    public async Task SubmitClaim_WhenOwnerHasOtherClaims()
    {
        SubmitClaimResult first = await _sandbox.SubmitAsync(FirstChat, Zone, _token);

        SubmitClaimResult extended = await _sandbox.SubmitAsync(FirstChat, NestedZone, _token);
        SubmitClaimResult second = await _sandbox.SubmitAsync(SecondChat, Zone, _token);

        IEnumerable<long> secondOverlapIds = second.Overlaps.Select(x => x.Other.Id);
        Assert.Empty(extended.Overlaps);
        Assert.Equal([first.ClaimId, extended.ClaimId], secondOverlapIds);
    }

    [Theory(DisplayName = "Історію не перечитано або вона без нової заявки: перетини невідомі, але номер заявки є і вона одна")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task SubmitClaim_WhenHistoryIsUnknown(bool isReadFailing)
    {
        _sandbox.Group.IsReadFailing = isReadFailing;
        _sandbox.Group.IsReadLagging = isReadFailing is false;

        SubmitClaimResult result = await _sandbox.SubmitAsync(FirstChat, Zone, _token);

        Assert.False(result.AreOverlapsKnown);
        Assert.Empty(result.Overlaps);
        Assert.Equal(1, result.ClaimId);
        Assert.Equal(1, _sandbox.Group.SentCount);
    }

    [Fact(DisplayName = "Заявку закриває й інший чат того самого власника; закрита вдруге не закривається")]
    public async Task CloseClaim_WhenOtherChatOfOwner()
    {
        SubmitClaimResult claim = await _sandbox.SubmitAsync(FirstChat, Zone, _token);
        CloseClaimRequest request = BuildClosing(claim.ClaimId);

        await _sandbox.Agents.CloseClaimAsync(request, _token);
        IReadOnlyList<Claim> activeClaims = await GetActiveClaimsAsync();
        DomainException exception = await Assert.ThrowsAsync<DomainException>(
            () => _sandbox.Agents.CloseClaimAsync(request, _token).AsTask());

        Assert.Empty(activeClaims);
        Assert.Equal(ErrorCode.ClaimNotFound, exception.Code);
    }

    [Fact(DisplayName = "Чужу заявку закрити не можна")]
    public async Task CloseClaim_WhenOwnedByColleague()
    {
        GroupMessage colleagueClaim = _sandbox.AddColleagueClaim(Zone);
        CloseClaimRequest request = BuildClosing(colleagueClaim.Id);

        DomainException exception = await Assert.ThrowsAsync<DomainException>(
            () => _sandbox.Agents.CloseClaimAsync(request, _token).AsTask());

        IReadOnlyList<Claim> activeClaims = await GetActiveClaimsAsync();
        Assert.Equal(ErrorCode.NotClaimOwner, exception.Code);
        Assert.Single(activeClaims);
    }

    [Fact(DisplayName = "Поки з'єднання живе, заявки читаються з пам'яті, а видалена заявка зникає")]
    public async Task GetActiveClaims_WhenHistoryIsInMemory()
    {
        GroupMessage colleagueClaim = _sandbox.AddColleagueClaim(Zone);
        await _sandbox.ReadMissedAsync(_token);
        int expectedReadCount = _sandbox.Group.ReadCount;

        IReadOnlyList<Claim> before = await GetActiveClaimsAsync();
        await _sandbox.PublishAsync(GroupEventKind.Deleted, colleagueClaim, _token);
        IReadOnlyList<Claim> after = await GetActiveClaimsAsync();

        Assert.Single(before);
        Assert.Empty(after);
        Assert.Equal(expectedReadCount, _sandbox.Group.ReadCount);
    }

    [Fact(DisplayName = "Тека поза підключеними проєктами: помилка «проєкт не знайдено»")]
    public async Task GetActiveClaims_WhenProjectIsUnknown()
    {
        AgentSession session = new() { SessionId = FirstChat, Folder = "C:/other" };

        DomainException exception = await Assert.ThrowsAsync<DomainException>(
            () => _sandbox.Agents.GetActiveClaimsAsync(session, _token).AsTask());

        Assert.Equal(ErrorCode.ProjectNotFound, exception.Code);
    }

    public void Dispose()
    {
        _sandbox.Dispose();
    }

    private static CloseClaimRequest BuildClosing(long claimId)
    {
        return new()
        {
            Session = HostSandbox.BuildSession(SecondChat),
            ClaimId = claimId,
            Kind = ClaimClosingKind.Done,
        };
    }

    private ValueTask<IReadOnlyList<Claim>> GetActiveClaimsAsync()
    {
        AgentSession session = HostSandbox.BuildSession(FirstChat);
        return _sandbox.Agents.GetActiveClaimsAsync(session, _token);
    }
}
