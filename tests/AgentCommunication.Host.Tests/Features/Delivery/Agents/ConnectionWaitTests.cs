using AgentCommunication.Domain.Connection;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Host.Resources;
using AgentCommunication.Host.Tests.Features.Claims.Mocks;
using AgentCommunication.Protocol.Agents;
using NSubstitute;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Delivery.Agents;

public sealed class ConnectionWaitTests : IDisposable
{
    private const string Chat = "chat-1";
    private const string Zone = "src";

    private readonly HostSandbox _sandbox = new();
    private readonly CancellationToken _token = CancellationToken.None;

    [Theory(DisplayName = "З'єднання не з'явилося за 8 секунд: «ще з'єднується», а не «увійдіть»")]
    [InlineData(ConnectionState.Unknown)]
    [InlineData(ConnectionState.Connecting)]
    public async Task Submit_WhenStillConnecting(ConnectionState state)
    {
        TimeSpan expectedWait = TimeSpan.FromSeconds(8);
        _sandbox.SetState(state);
        DateTimeOffset start = _sandbox.Clock.GetUtcNow();

        DomainException exception = await SubmitWithFailureAsync();

        TimeSpan waited = _sandbox.Clock.GetUtcNow() - start;
        Assert.Equal(ErrorCode.NotConnected, exception.Code);
        Assert.Equal(Texts.Claims_StillConnecting, exception.Message);
        Assert.Equal(expectedWait, waited);
    }

    [Theory(DisplayName = "Входу немає: одразу «увійдіть у вікні», без очікування")]
    [InlineData(ConnectionState.NoKey)]
    [InlineData(ConnectionState.WaitingForQrScan)]
    [InlineData(ConnectionState.WaitingForPassword)]
    public async Task Submit_WhenSignedOut(ConnectionState state)
    {
        _sandbox.SetState(state);
        DateTimeOffset expectedTime = _sandbox.Clock.GetUtcNow();

        DomainException exception = await SubmitWithFailureAsync();

        Assert.Equal(ErrorCode.NotConnected, exception.Code);
        Assert.Equal(Texts.Claims_NotConnected, exception.Message);
        Assert.Equal(expectedTime, _sandbox.Clock.GetUtcNow());
    }

    [Fact(DisplayName = "Збій зв'язку буває й за збереженого входу: увійти не просимо")]
    public async Task Submit_WhenConnectionFailed()
    {
        _sandbox.SetState(ConnectionState.Failed);

        DomainException exception = await SubmitWithFailureAsync();

        Assert.Equal(ErrorCode.NotConnected, exception.Code);
        Assert.Equal(Texts.Claims_ConnectionFailed, exception.Message);
    }

    [Fact(DisplayName = "З'єднання з'явилося під час очікування: заявку подано")]
    public async Task Submit_WhenConnectedLater()
    {
        ConnectionStatus connecting = new() { State = ConnectionState.Connecting };
        ConnectionStatus connected = new() { State = ConnectionState.Connected, UserId = FakeGroup.OwnerId };
        _sandbox.Connection.Status.Returns(connecting, connecting, connected);

        SubmitClaimResult result = await _sandbox.SubmitAsync(Chat, Zone, _token);

        Assert.True(result.AreOverlapsKnown);
        Assert.Equal(1, _sandbox.Group.SentCount);
    }

    public void Dispose()
    {
        _sandbox.Dispose();
    }

    private async ValueTask<DomainException> SubmitWithFailureAsync()
    {
        return await Assert.ThrowsAsync<DomainException>(() => _sandbox.SubmitAsync(Chat, Zone, _token).AsTask());
    }
}
