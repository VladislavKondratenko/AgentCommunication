using AgentCommunication.Desktop.Features.Account;
using AgentCommunication.Desktop.Features.Login;
using AgentCommunication.Desktop.Features.Login.ApiKeys;
using AgentCommunication.Desktop.Features.Shared.Dialogs;
using AgentCommunication.Desktop.Tests.Mocks;
using AgentCommunication.Domain.Connection;
using AgentCommunication.Protocol.Versions;
using NSubstitute;
using Xunit;

namespace AgentCommunication.Desktop.Tests.Features.Account;

public sealed class AccountPageViewModelTests : IDisposable
{
    private readonly DesktopFixture _desktop = new();

    [Fact(DisplayName = "На сторінці видно версію запущеної програми")]
    public async Task VersionText_WhenOpened()
    {
        AccountPageViewModel page = await OpenPageAsync(false);

        Assert.EndsWith($" {ProgramVersion.Current}", page.VersionText);
    }

    [Fact(DisplayName = "Без підтвердження вихід не виконується")]
    public async Task CloseSession_WhenNotConfirmed_DoesNothing()
    {
        AccountPageViewModel page = await OpenPageAsync(false);

        await page.CloseSessionCommand.ExecuteAsync(CancellationToken.None);

        await _desktop.Host.DidNotReceive().CloseSessionAsync(Arg.Any<CancellationToken>());
    }

    [Theory(DisplayName = "Після виходу вікно показує вхід, навіть якщо зв'язку вже немає")]
    [InlineData(ConnectionState.Connecting)]
    [InlineData(ConnectionState.Failed)]
    [InlineData(ConnectionState.WaitingForQrScan)]
    public async Task CloseSession_WhenConfirmed_OpensLogin(ConnectionState nextState)
    {
        AccountPageViewModel page = await OpenPageAsync(true);
        _desktop.SetStatus(Samples.BuildStatus(nextState));

        await page.CloseSessionCommand.ExecuteAsync(CancellationToken.None);

        await _desktop.Host.Received(1).CloseSessionAsync(Arg.Any<CancellationToken>());
        Assert.IsType<LoginViewModel>(_desktop.Shell.Content);
    }

    [Fact(DisplayName = "Заміна ключа не розриває зв'язку, доки новий ключ не введено")]
    public async Task ReplaceKey_CanReturn()
    {
        AccountPageViewModel page = await OpenPageAsync(true);

        await page.ReplaceKeyCommand.ExecuteAsync(CancellationToken.None);
        KeyStepViewModel keyStep = _desktop.GetStep<KeyStepViewModel>();
        keyStep.ReturnCommand.Execute(null);

        await _desktop.Host.DidNotReceive().CloseSessionAsync(Arg.Any<CancellationToken>());
        Assert.Same(_desktop.Workspace, _desktop.Shell.Content);
        Assert.Same(page, _desktop.Workspace.Page);
    }

    [Fact(DisplayName = "Новий ключ прийнято: вікно лишається на вході, а не повертається до проєктів")]
    public async Task ReplaceKey_WhenSubmitted_StaysInLogin()
    {
        AccountPageViewModel page = await OpenPageAsync(true);
        await page.ReplaceKeyCommand.ExecuteAsync(CancellationToken.None);
        KeyStepViewModel keyStep = _desktop.GetStep<KeyStepViewModel>();
        keyStep.ApiId = Samples.ApiId;
        keyStep.ApiHash = Samples.ApiHash;
        _desktop.SetStatus(Samples.BuildStatus(ConnectionState.Connecting));

        await keyStep.SubmitCommand.ExecuteAsync(CancellationToken.None);

        Assert.IsType<ConnectingStepViewModel>(_desktop.Login.Step);
        Assert.Same(_desktop.Login, _desktop.Shell.Content);
    }

    [Fact(DisplayName = "Пауза для всіх увімкнена, лише коли на паузі кожен проєкт")]
    public async Task PauseForAll_SavesChoice()
    {
        AccountPageViewModel page = await OpenPageAsync(false);
        bool wasPaused = page.PauseForAll.Value;

        page.PauseForAll.Value = true;

        await _desktop.Host.Received(1).UpdatePauseForAllAsync(true, Arg.Any<CancellationToken>());
        Assert.False(wasPaused);
    }

    public void Dispose() => _desktop.Dispose();

    private async ValueTask<AccountPageViewModel> OpenPageAsync(bool isConfirmed)
    {
        _desktop.ConfirmationDialog.ConfirmAsync(Arg.Any<ConfirmationRequest>(), Arg.Any<CancellationToken>())
            .Returns(isConfirmed);
        await _desktop.OpenAsync(ConnectionState.Connected);
        _desktop.Navigator.OpenAccount();
        return _desktop.GetPage<AccountPageViewModel>();
    }
}
