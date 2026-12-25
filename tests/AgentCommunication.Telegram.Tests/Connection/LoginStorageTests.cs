using AgentCommunication.Domain.Connection;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Telegram.Connection;
using AgentCommunication.Telegram.Gateway;
using AgentCommunication.Telegram.Tests.Mocks;
using Xunit;

namespace AgentCommunication.Telegram.Tests.Connection;

public sealed class LoginStorageTests
{
    private static readonly TimeSpan WaitLimit = TimeSpan.FromSeconds(10);

    private readonly TaskCompletionSource _closing = new();
    private readonly TaskCompletionSource _answer = new();

    [Fact(DisplayName = "Людина закрила вікно посеред виходу: вихід доходить до кінця, сесії на диску немає")]
    public async Task CloseSessionAsync_WhenRequestIsCancelled() =>
        await AssertRemovedWhenCancelledAsync((connection, token) => connection.CloseSessionAsync(token));

    [Fact(DisplayName = "Вікно закрито посеред зміни акаунта: стара сесія зникає, новий вхід починається")]
    public async Task ResetLoginAsync_WhenRequestIsCancelled() =>
        await AssertRemovedWhenCancelledAsync((connection, token) => connection.ResetLoginAsync(token));

    [Fact(DisplayName = "Вікно закрито посеред входу з новим ключем: стара сесія зникає, новий вхід починається")]
    public async Task StartLoginAsync_WhenRequestIsCancelled() =>
        await AssertRemovedWhenCancelledAsync(
            (connection, token) => connection.StartLoginAsync(ConnectionFixture.Key, token));

    [Fact(DisplayName = "Неочікуваний збій виходу в Telegram не лишає сесії на диску")]
    public async Task CloseSessionAsync_WhenGatewayBreaks()
    {
        InvalidOperationException failure = new("broken");
        await using ConnectionFixture fixture = new(_ => new() { Close = _ => Task.FromException(failure) });
        await fixture.ResumeSavedLoginAsync();

        await fixture.Connection.CloseSessionAsync(CancellationToken.None);

        Assert.False(fixture.SavedLogin.HasSession);
        Assert.NotNull(fixture.Connection.Status.ErrorText);
    }

    [Fact(DisplayName = "Сесію не вдалося видалити: стан Failed із поясненням двома мовами, а не «підключено»")]
    public async Task CloseSessionAsync_WhenDiskFails()
    {
        await using ConnectionFixture fixture = new();
        await fixture.ResumeSavedLoginAsync();
        fixture.Store.DeleteFailure = new UnauthorizedAccessException();

        DomainException exception = await Assert.ThrowsAsync<DomainException>(
            () => fixture.Connection.CloseSessionAsync(CancellationToken.None).AsTask());

        Assert.Equal(ErrorCode.Internal, exception.Code);
        AssertFailed(fixture, "could not be deleted", "не вдалося видалити");
    }

    [Fact(DisplayName = "Ключ не вдалося записати: стан Failed із поясненням двома мовами, а не «підключено»")]
    public async Task StartLoginAsync_WhenDiskFails()
    {
        await using ConnectionFixture fixture = new();
        await fixture.ResumeSavedLoginAsync();
        fixture.Store.WriteFailure = new IOException();

        DomainException exception = await Assert.ThrowsAsync<DomainException>(
            () => fixture.Connection.StartLoginAsync(ConnectionFixture.Key, CancellationToken.None).AsTask());

        Assert.Equal(ErrorCode.Internal, exception.Code);
        AssertFailed(fixture, "could not be read or saved", "не вдалося прочитати чи зберегти");
    }

    [Fact(DisplayName = "Сесію не збережено: людина бачить це при «підключено», а після вдалого запису — вже ні")]
    public async Task Status_WhenSessionIsNotSaved()
    {
        await using ConnectionFixture fixture = new();
        fixture.SaveLogin();
        fixture.Store.WriteFailure = new IOException();

        await fixture.Connection.ResumeAsync(CancellationToken.None);
        ConnectionStatus unsaved = await fixture.WaitForStateAsync(ConnectionState.Connected);
        fixture.Store.WriteFailure = null;
        GatewayRequest request = Assert.Single(fixture.Factory.Requests);
        request.SaveSession(FakeGatewayFactory.SavedSession);

        Assert.NotNull(unsaved.ErrorText);
        Assert.Null(fixture.Connection.Status.ErrorText);
    }

    private static void AssertFailed(ConnectionFixture fixture, string expectedEnglish, string expectedUkrainian)
    {
        string? english = fixture.ReadErrorText("en-US");
        string? ukrainian = fixture.ReadErrorText("uk-UA");
        Assert.Equal(ConnectionState.Failed, fixture.Connection.Status.State);
        Assert.Contains(expectedEnglish, english, StringComparison.Ordinal);
        Assert.Contains(expectedUkrainian, ukrainian, StringComparison.Ordinal);
    }

    private async Task AssertRemovedWhenCancelledAsync(
        Func<TelegramConnection, CancellationToken, ValueTask> startCommand)
    {
        await using ConnectionFixture fixture = new(
            _ => new() { Close = WaitForAnswerAsync },
            _ => new() { QrLogin = LoginScripts.PublishFirstCodeAsync });
        await fixture.ResumeSavedLoginAsync();
        using CancellationTokenSource cancellation = new();

        Task command = startCommand(fixture.Connection, cancellation.Token).AsTask();
        await _closing.Task.WaitAsync(WaitLimit);
        await cancellation.CancelAsync();
        _answer.SetResult();
        await command.WaitAsync(WaitLimit);
        ConnectionStatus status = await fixture.WaitForStateAsync(ConnectionState.WaitingForQrScan);

        Assert.False(fixture.SavedLogin.HasSession);
        Assert.Null(status.ErrorText);
    }

    private async Task WaitForAnswerAsync(CancellationToken cancellationToken)
    {
        _closing.SetResult();
        await _answer.Task.WaitAsync(cancellationToken);
    }
}
