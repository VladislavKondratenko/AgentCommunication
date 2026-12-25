using AgentCommunication.Desktop.Features.Login.Answers;
using AgentCommunication.Desktop.Features.Login.QrCodes;
using AgentCommunication.Desktop.Tests.Mocks;
using AgentCommunication.Domain.Connection;
using NSubstitute;
using Xunit;

namespace AgentCommunication.Desktop.Tests.Features.Login.Answers;

public sealed class AnswerStepViewModelTests : IDisposable
{
    private const string Password = "example password";

    private readonly DesktopFixture _desktop = new();

    [Fact(DisplayName = "Пароль надіслано й одразу стерто з поля")]
    public async Task Submit_ClearsPassword()
    {
        LoginAnswer expected = new() { Kind = LoginAnswerKind.Password, Value = Password };
        await _desktop.OpenAsync(ConnectionState.WaitingForPassword);
        AnswerStepViewModel step = _desktop.GetStep<AnswerStepViewModel>();
        step.Answer = Password;

        await step.SubmitCommand.ExecuteAsync(CancellationToken.None);

        await _desktop.Host.Received(1).SubmitLoginAnswerAsync(expected, Arg.Any<CancellationToken>());
        Assert.Equal(string.Empty, step.Answer);
    }

    [Fact(DisplayName = "Порожнє не надсилається, екран підказує, що ввести")]
    public async Task Submit_WhenEmpty_ShowsHint()
    {
        await _desktop.OpenAsync(ConnectionState.WaitingForCode);
        AnswerStepViewModel step = _desktop.GetStep<AnswerStepViewModel>();

        await step.SubmitCommand.ExecuteAsync(CancellationToken.None);

        await _desktop.Host.DidNotReceive().SubmitLoginAnswerAsync(Arg.Any<LoginAnswer>(), Arg.Any<CancellationToken>());
        Assert.Equal(step.Text.InvalidText, step.ErrorText);
    }

    [Fact(DisplayName = "«Увійти за номером» відкриває номер, «Назад» повертає QR-код без звернення до процесу")]
    public async Task Return_FromPhone_OpensQrCode()
    {
        await _desktop.OpenAsync(ConnectionState.WaitingForQrScan);
        _desktop.GetStep<QrStepViewModel>().SelectPhoneCommand.Execute(null);
        AnswerStepViewModel step = _desktop.GetStep<AnswerStepViewModel>();

        await step.ReturnCommand.ExecuteAsync(CancellationToken.None);

        await _desktop.Host.DidNotReceive().ResetLoginAsync(Arg.Any<CancellationToken>());
        Assert.IsType<QrStepViewModel>(_desktop.Login.Step);
    }

    [Fact(DisplayName = "«Назад» із коду починає вхід заново")]
    public async Task Return_FromCode_ResetsLogin()
    {
        await _desktop.OpenAsync(ConnectionState.WaitingForCode);
        AnswerStepViewModel step = _desktop.GetStep<AnswerStepViewModel>();

        await step.ReturnCommand.ExecuteAsync(CancellationToken.None);

        await _desktop.Host.Received(1).ResetLoginAsync(Arg.Any<CancellationToken>());
    }

    [Fact(DisplayName = "Повторне опитування не стирає введеного")]
    public async Task Poll_KeepsTypedText()
    {
        await _desktop.OpenAsync(ConnectionState.WaitingForPassword);
        AnswerStepViewModel step = _desktop.GetStep<AnswerStepViewModel>();
        step.Answer = Password;

        await _desktop.Monitor.FetchAsync(CancellationToken.None);

        Assert.Same(step, _desktop.Login.Step);
        Assert.Equal(Password, step.Answer);
    }

    public void Dispose() => _desktop.Dispose();
}
