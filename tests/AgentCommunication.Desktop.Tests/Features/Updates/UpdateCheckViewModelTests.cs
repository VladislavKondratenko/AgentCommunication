using AgentCommunication.Desktop.Features.Account;
using AgentCommunication.Desktop.Features.Updates;
using AgentCommunication.Desktop.Resources;
using AgentCommunication.Desktop.Tests.Mocks;
using AgentCommunication.Domain.Connection;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Xunit;

namespace AgentCommunication.Desktop.Tests.Features.Updates;

public sealed class UpdateCheckViewModelTests : IDisposable
{
    private const string NewVersion = "0.2.0-beta.1";

    private readonly DesktopFixture _desktop = new();

    [Fact(DisplayName = "Новішої версії немає — рядок каже, що версія найновіша, і дає перевірити знову (X66)")]
    public async Task Action_WhenVersionIsLatest()
    {
        UpdateCheckViewModel check = await OpenCheckAsync();
        SetFound(null);

        await check.ActionCommand.ExecuteAsync(CancellationToken.None);

        Assert.Equal(Texts.UpdateLatest, check.Details);
        Assert.Equal(Texts.UpdateCheck, check.ActionText);
        Assert.False(check.IsFailed);
    }

    [Fact(DisplayName = "Поки триває перевірка, рядок про це каже (X66)")]
    public async Task Action_WhenChecking()
    {
        UpdateCheckViewModel check = await OpenCheckAsync();
        TaskCompletionSource<string?> answer = new();
        ValueTask<string?> pending = new(answer.Task);
        _desktop.UpdateClient.FindNewVersionAsync(Arg.Any<CancellationToken>()).Returns(pending);

        Task checking = check.ActionCommand.ExecuteAsync(CancellationToken.None).AsTask();
        string details = check.Details;
        answer.SetResult(null);
        await checking;

        Assert.Equal(Texts.UpdateChecking, details);
    }

    [Fact(DisplayName = "Знайдену версію видно й після «Пізніше», а та сама кнопка її встановлює (X66)")]
    public async Task Action_WhenVersionWasPostponed()
    {
        UpdateCheckViewModel check = await OpenCheckAsync();
        SetFound(NewVersion);
        await check.ActionCommand.ExecuteAsync(CancellationToken.None);
        bool wasBannerVisible = _desktop.Update.IsVisible;
        _desktop.Update.PostponeCommand.Execute(null);
        string actionText = check.ActionText;

        await check.ActionCommand.ExecuteAsync(CancellationToken.None);

        Assert.True(wasBannerVisible);
        Assert.Equal(Texts.UpdateNow, actionText);
        _desktop.UpdateClient.Received(1).ApplyAndRestart();
    }

    [Fact(DisplayName = "GitHub не відповів — людина, яка попросила перевірити, бачить збій і може повторити (X66)")]
    public async Task Action_WhenCheckFails()
    {
        UpdateCheckViewModel check = await OpenCheckAsync();
        HttpRequestException failure = new();
        _desktop.UpdateClient.FindNewVersionAsync(Arg.Any<CancellationToken>()).ThrowsAsync(failure);

        await check.ActionCommand.ExecuteAsync(CancellationToken.None);

        Assert.True(check.IsFailed);
        Assert.Equal(Texts.UpdateCheckFailed, check.Details);
        Assert.Equal(Texts.UpdateCheck, check.ActionText);
    }

    public void Dispose() => _desktop.Dispose();

    private async ValueTask<UpdateCheckViewModel> OpenCheckAsync()
    {
        await _desktop.OpenAsync(ConnectionState.Connected);
        _desktop.Navigator.OpenAccount();
        return _desktop.GetPage<AccountPageViewModel>().UpdateCheck;
    }

    private void SetFound(string? version)
    {
        _desktop.UpdateClient.FindNewVersionAsync(Arg.Any<CancellationToken>()).Returns(version);
    }
}
