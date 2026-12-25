using AgentCommunication.Domain.Connection;
using AgentCommunication.Telegram.Gateway;
using AgentCommunication.Telegram.Notices;
using AgentCommunication.Telegram.Tests.Mocks;
using Xunit;

namespace AgentCommunication.Telegram.Tests.Connection;

public sealed class SavedSessionTests
{
    [Fact(DisplayName = "Без ключа відновлювати нічого")]
    public async Task ResumeAsync_WhenKeyIsMissing()
    {
        await using ConnectionFixture fixture = new();

        await fixture.Connection.ResumeAsync(CancellationToken.None);

        Assert.Equal(ConnectionState.NoKey, fixture.Connection.Status.State);
        Assert.Empty(fixture.Factory.Requests);
    }

    [Fact(DisplayName = "Ключ є, сесії немає: одразу очікування QR-коду")]
    public async Task ResumeAsync_WhenSessionIsMissing()
    {
        await using ConnectionFixture fixture = new(_ => new() { QrLogin = LoginScripts.PublishFirstCodeAsync });
        fixture.SavedLogin.WriteKey(ConnectionFixture.Key);

        await fixture.Connection.ResumeAsync(CancellationToken.None);
        ConnectionStatus status = await fixture.WaitForStateAsync(ConnectionState.WaitingForQrScan);

        Assert.Equal(LoginScripts.FirstUrl, status.QrLoginUrl);
        Assert.Equal("1234•••", status.MaskedApiId);
    }

    [Fact(DisplayName = "Мережі немає: стан Failed, пауза й повтор, сесія лишається")]
    public async Task ResumeAsync_WhenNetworkFails()
    {
        await using ConnectionFixture fixture = new(BuildOffline, BuildOffline, _ => new());
        fixture.SaveLogin();

        await fixture.Connection.ResumeAsync(CancellationToken.None);
        await fixture.WaitForStateAsync(ConnectionState.Connected);

        TimeSpan[] expectedPauses = [TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(10)];
        Assert.Equal(expectedPauses, fixture.Time.Pauses);
        Assert.All(fixture.Factory.Requests, x => Assert.Equal(FakeGatewayFactory.SavedSession, x.SavedSession));
        Assert.True(fixture.SavedLogin.HasSession);
    }

    [Fact(DisplayName = "Робоче з'єднання втрачено: відновлюється зі збереженої сесії")]
    public async Task Status_WhenConnectionIsLost()
    {
        FakeGateway first = new();
        await using ConnectionFixture fixture = new(_ => first, _ => new());
        fixture.SaveLogin();
        await fixture.Connection.ResumeAsync(CancellationToken.None);
        await fixture.WaitForStateAsync(ConnectionState.Connected);

        first.Fail(new(GatewayFailure.Unavailable, NoticeCode.ConnectionLost));
        await fixture.WaitForAsync(x => x.State == ConnectionState.Connected && fixture.Factory.Requests.Count == 2);

        Assert.True(fixture.SavedLogin.HasSession);
    }

    [Fact(DisplayName = "Telegram завершив сеанс: сесія видаляється, починається вхід за QR-кодом із поясненням")]
    public async Task ResumeAsync_WhenSessionIsRevoked()
    {
        GatewayException revoked = new(GatewayFailure.Revoked, NoticeCode.LoginRevoked);
        await using ConnectionFixture fixture = new(
            _ => new() { Resume = () => Task.FromException<TelegramAccount>(revoked) },
            _ => new() { QrLogin = LoginScripts.PublishFirstCodeAsync });
        fixture.SaveLogin();

        await fixture.Connection.ResumeAsync(CancellationToken.None);
        ConnectionStatus status = await fixture.WaitForStateAsync(ConnectionState.WaitingForQrScan);

        Assert.NotNull(status.ErrorText);
        Assert.False(fixture.SavedLogin.HasSession);
    }

    [Fact(DisplayName = "Вихід: сеанс завершено в Telegram, сесії на диску немає, ключ лишається")]
    public async Task CloseSessionAsync_WhenConnected()
    {
        FakeGateway gateway = new();
        await using ConnectionFixture fixture = new(_ => gateway, _ => new() { QrLogin = LoginScripts.PublishFirstCodeAsync });
        fixture.SaveLogin();
        await fixture.Connection.ResumeAsync(CancellationToken.None);
        await fixture.WaitForStateAsync(ConnectionState.Connected);

        await fixture.Connection.CloseSessionAsync(CancellationToken.None);
        ConnectionStatus status = await fixture.WaitForStateAsync(ConnectionState.WaitingForQrScan);

        Assert.Equal(1, gateway.CloseCount);
        Assert.False(fixture.SavedLogin.HasSession);
        Assert.Equal(ConnectionFixture.Key, fixture.SavedLogin.ReadKey());
        Assert.Null(status.ErrorText);
    }

    [Fact(DisplayName = "Вихід без зв'язку: сесію видалено, а людину попереджено, що сеанс у Telegram лишився")]
    public async Task CloseSessionAsync_WhenTelegramIsUnreachable()
    {
        GatewayException offline = new(GatewayFailure.Unavailable, NoticeCode.NoConnection);
        await using ConnectionFixture fixture = new(
            _ => new() { Close = _ => Task.FromException(offline) },
            _ => new() { QrLogin = LoginScripts.PublishFirstCodeAsync });
        fixture.SaveLogin();
        await fixture.Connection.ResumeAsync(CancellationToken.None);
        await fixture.WaitForStateAsync(ConnectionState.Connected);

        await fixture.Connection.CloseSessionAsync(CancellationToken.None);
        ConnectionStatus status = await fixture.WaitForStateAsync(ConnectionState.WaitingForQrScan);

        Assert.False(fixture.SavedLogin.HasSession);
        Assert.NotNull(status.ErrorText);
    }

    [Fact(DisplayName = "Запізнілий запис скасованого входу не повертає видаленої сесії")]
    public async Task ResetLoginAsync_WhenOldClientSavesLate()
    {
        await using ConnectionFixture fixture = new(_ => new(), _ => new() { QrLogin = LoginScripts.PublishFirstCodeAsync });
        fixture.SaveLogin();
        await fixture.Connection.ResumeAsync(CancellationToken.None);
        await fixture.WaitForStateAsync(ConnectionState.Connected);

        await fixture.Connection.ResetLoginAsync(CancellationToken.None);
        GatewayRequest oldRequest = fixture.Factory.Requests.First();
        oldRequest.SaveSession(FakeGatewayFactory.SavedSession);

        Assert.False(fixture.SavedLogin.HasSession);
    }

    private static FakeGateway BuildOffline(GatewayRequest request)
    {
        GatewayException offline = new(GatewayFailure.Unavailable, NoticeCode.NoConnection);
        return new() { Resume = () => Task.FromException<TelegramAccount>(offline) };
    }
}
