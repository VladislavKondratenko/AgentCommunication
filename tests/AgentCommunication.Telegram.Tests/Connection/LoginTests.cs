using AgentCommunication.Domain.Connection;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Telegram.Gateway;
using AgentCommunication.Telegram.Notices;
using AgentCommunication.Telegram.Tests.Mocks;
using Xunit;

namespace AgentCommunication.Telegram.Tests.Connection;

public sealed class LoginTests
{
    private const string SecondUrl = "tg://login?token=second";
    private const string Phone = "+380000000000";
    private const string Code = "12345";
    private const string Password = "a b";

    [Fact(DisplayName = "Вхід за QR-кодом: посилання оновлюється, потім питають пароль, сесія зберігається лише після входу")]
    public async Task StartLoginAsync_WhenPasswordIsRequired()
    {
        TaskCompletionSource refresh = new();
        TaskCompletionSource scan = new();
        await using ConnectionFixture fixture = new(request => BuildQrLogin(request, refresh.Task, scan.Task));

        await fixture.Connection.StartLoginAsync(ConnectionFixture.Key, CancellationToken.None);
        await fixture.WaitForAsync(x => x.QrLoginUrl == LoginScripts.FirstUrl);
        refresh.SetResult();
        await fixture.WaitForAsync(x => x.QrLoginUrl == SecondUrl);
        scan.SetResult();
        ConnectionStatus asking = await fixture.WaitForStateAsync(ConnectionState.WaitingForPassword);
        bool wasSavedEarly = fixture.SavedLogin.HasSession;
        await fixture.SubmitAsync(LoginAnswerKind.Password, Password);
        ConnectionStatus connected = await fixture.WaitForStateAsync(ConnectionState.Connected);

        Assert.Null(asking.QrLoginUrl);
        Assert.False(wasSavedEarly);
        Assert.Equal(FakeGateway.Account.Name, connected.AccountName);
        Assert.Equal(FakeGateway.Account.UserId, connected.UserId);
        Assert.Equal(FakeGatewayFactory.SavedSession, fixture.SavedLogin.ReadSession());
    }

    [Fact(DisplayName = "Вхід за номером: телефон, код, пароль")]
    public async Task SubmitAnswerAsync_WhenPhoneLogin()
    {
        string? usedPhone = null;
        await using ConnectionFixture fixture = new(
            _ => new() { QrLogin = LoginScripts.PublishFirstCodeAsync },
            request => new()
            {
                PhoneLogin = (phone, _) =>
                {
                    usedPhone = phone;
                    return LoginScripts.CheckAnswersAsync(
                        request, (LoginAnswerKind.Code, Code), (LoginAnswerKind.Password, Password));
                },
            });
        await fixture.Connection.StartLoginAsync(ConnectionFixture.Key, CancellationToken.None);
        await fixture.WaitForStateAsync(ConnectionState.WaitingForQrScan);

        await fixture.SubmitAsync(LoginAnswerKind.Phone, "+38 (000) 000-00-00");
        await fixture.WaitForStateAsync(ConnectionState.WaitingForCode);
        await fixture.SubmitAsync(LoginAnswerKind.Code, "123 45");
        await fixture.WaitForStateAsync(ConnectionState.WaitingForPassword);
        await fixture.SubmitAsync(LoginAnswerKind.Password, Password);
        await fixture.WaitForStateAsync(ConnectionState.Connected);

        Assert.Equal(Phone, usedPhone);
    }

    [Fact(DisplayName = "Код питають удруге: стан пояснює, що попередній неправильний, мовою того, хто читає")]
    public async Task Status_WhenCodeIsWrong()
    {
        await using ConnectionFixture fixture = new(request => new()
        {
            PhoneLogin = (_, _) => LoginScripts.CheckAnswersAsync(request, (LoginAnswerKind.Code, "1"), (LoginAnswerKind.Code, "2")),
        });
        fixture.SavedLogin.WriteKey(ConnectionFixture.Key);
        await fixture.SubmitAsync(LoginAnswerKind.Phone, Phone);
        ConnectionStatus first = await fixture.WaitForStateAsync(ConnectionState.WaitingForCode);

        await fixture.SubmitAsync(LoginAnswerKind.Code, "1");
        await fixture.WaitForAsync(x => x.State == ConnectionState.WaitingForCode && x.ErrorText is not null);

        Assert.Null(first.ErrorText);
        Assert.Equal("Код неправильний.", fixture.ReadErrorText("uk-UA"));
        Assert.Equal("The code is wrong.", fixture.ReadErrorText("de-DE"));
    }

    [Fact(DisplayName = "Відповідь, якої не чекають, — помилка вводу")]
    public async Task SubmitAnswerAsync_WhenNothingIsAsked()
    {
        await using ConnectionFixture fixture = new();

        DomainException exception = await Assert.ThrowsAsync<DomainException>(
            () => fixture.SubmitAsync(LoginAnswerKind.Code, Code));

        Assert.Equal(ErrorCode.InvalidInput, exception.Code);
    }

    [Fact(DisplayName = "Зв'язок зник, доки чекали на код: запізніла відповідь — помилка, а не вічне «з'єднуємось»")]
    public async Task SubmitAnswerAsync_WhenLoginHasEnded()
    {
        TaskCompletionSource<TelegramAccount> login = new();
        GatewayException offline = new(GatewayFailure.Unavailable, NoticeCode.NoConnection);
        await using ConnectionFixture fixture = new(request => new()
        {
            PhoneLogin = (_, _) =>
            {
                _ = LoginScripts.CheckAnswersAsync(request, (LoginAnswerKind.Code, Code));
                return login.Task;
            },
        });
        fixture.SavedLogin.WriteKey(ConnectionFixture.Key);
        await fixture.SubmitAsync(LoginAnswerKind.Phone, Phone);
        await fixture.WaitForStateAsync(ConnectionState.WaitingForCode);

        login.SetException(offline);
        await fixture.WaitForStateAsync(ConnectionState.Failed);
        DomainException exception = await Assert.ThrowsAsync<DomainException>(
            () => fixture.SubmitAsync(LoginAnswerKind.Code, Code));

        Assert.Equal(ErrorCode.InvalidInput, exception.Code);
        Assert.Equal(ConnectionState.Failed, fixture.Connection.Status.State);
    }

    [Theory(DisplayName = "Неправильний ключ відхиляється до звернення до Telegram")]
    [InlineData(0, "0123456789abcdef0123456789abcdef")]
    [InlineData(1, "0123")]
    [InlineData(1, "zzzz456789abcdef0123456789abcdef")]
    public async Task StartLoginAsync_WhenKeyIsInvalid(int apiId, string apiHash)
    {
        ApiKey key = new() { ApiId = apiId, ApiHash = apiHash };
        await using ConnectionFixture fixture = new();

        DomainException exception = await Assert.ThrowsAsync<DomainException>(
            () => fixture.Connection.StartLoginAsync(key, CancellationToken.None).AsTask());

        Assert.Equal(ErrorCode.InvalidInput, exception.Code);
        Assert.Empty(fixture.Factory.Requests);
    }

    private static FakeGateway BuildQrLogin(GatewayRequest request, Task refresh, Task scan)
    {
        return new()
        {
            QrLogin = async (publishUrl, _) =>
            {
                publishUrl(LoginScripts.FirstUrl);
                await refresh;
                publishUrl(SecondUrl);
                await scan;
                return await LoginScripts.CheckAnswersAsync(request, (LoginAnswerKind.Password, Password));
            },
        };
    }
}
