using AgentCommunication.Desktop.Features.Login.ApiKeys;
using AgentCommunication.Desktop.Features.Login.QrCodes;
using AgentCommunication.Desktop.Tests.Mocks;
using AgentCommunication.Domain.Connection;
using AgentCommunication.Domain.Errors;
using NSubstitute;
using Xunit;

namespace AgentCommunication.Desktop.Tests.Features.Login.ApiKeys;

public sealed class KeyStepViewModelTests : IDisposable
{
    private readonly DesktopFixture _desktop = new();

    [Fact(DisplayName = "Ключ надіслано: поля порожні, далі QR-код")]
    public async Task Submit_ClearsFieldsAndOpensQrCode()
    {
        KeyStepViewModel step = await OpenFilledStepAsync();
        _desktop.SetStatus(Samples.BuildStatus(ConnectionState.WaitingForQrScan));

        await step.SubmitCommand.ExecuteAsync(CancellationToken.None);

        await _desktop.Host.Received(1).StartLoginAsync(Arg.Any<ApiKey>(), Arg.Any<CancellationToken>());
        Assert.Equal(string.Empty, step.ApiId);
        Assert.Equal(string.Empty, step.ApiHash);
        Assert.IsType<QrStepViewModel>(_desktop.Login.Step);
    }

    [Fact(DisplayName = "Процес відмовив: причина на екрані, секрет усе одно стерто")]
    public async Task Submit_WhenRefused_ClearsSecret()
    {
        const string reason = "Telegram не прийняв ключ.";
        DomainException refusal = new(ErrorCode.TelegramFailed, reason);
        _desktop.Host.StartLoginAsync(Arg.Any<ApiKey>(), Arg.Any<CancellationToken>()).Returns(ValueTask.FromException(refusal));
        KeyStepViewModel step = await OpenFilledStepAsync();

        await step.SubmitCommand.ExecuteAsync(CancellationToken.None);

        Assert.Equal(reason, step.ErrorText);
        Assert.Equal(string.Empty, step.ApiHash);
    }

    [Fact(DisplayName = "«Отримати ключ» відкриває сторінку Telegram і розгортає інструкцію")]
    public async Task OpenKeyPage_ExpandsHelp()
    {
        Uri expected = new("https://my.telegram.org/apps");
        KeyStepViewModel step = await OpenFilledStepAsync();
        bool wasOpen = step.IsHelpOpen;

        await step.OpenKeyPageCommand.ExecuteAsync(CancellationToken.None);

        await _desktop.LinkOpener.Received(1).OpenAsync(expected, Arg.Any<CancellationToken>());
        Assert.False(wasOpen);
        Assert.True(step.IsHelpOpen);
    }

    [Fact(DisplayName = "Назва для форми Telegram копіюється в буфер")]
    public async Task Copy_WritesValue()
    {
        const string expected = "agentcomm";
        KeyStepViewModel step = await OpenFilledStepAsync();

        await step.ShortName.CopyCommand.ExecuteAsync(CancellationToken.None);

        await _desktop.Clipboard.Received(1).WriteAsync(expected, Arg.Any<CancellationToken>());
        Assert.True(step.ShortName.IsCopied);
    }

    public void Dispose() => _desktop.Dispose();

    private async ValueTask<KeyStepViewModel> OpenFilledStepAsync()
    {
        await _desktop.OpenAsync(ConnectionState.NoKey);
        KeyStepViewModel step = _desktop.GetStep<KeyStepViewModel>();
        step.ApiId = Samples.ApiId;
        step.ApiHash = Samples.ApiHash;
        return step;
    }
}
