using AgentCommunication.Desktop.Features.Account;
using AgentCommunication.Desktop.Features.Tray;
using AgentCommunication.Desktop.Tests.Mocks;
using AgentCommunication.Domain.Connection;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Domain.Projects;
using NSubstitute;
using Xunit;

namespace AgentCommunication.Desktop.Tests.Features.Tray;

public sealed class TrayViewModelTests : IDisposable
{
    private readonly DesktopFixture _desktop = new();

    [Theory(DisplayName = "Підказка каже стан словом; пауза доступна лише після входу")]
    [InlineData(ConnectionState.Connected, "Agent Communication — Працює", true)]
    [InlineData(ConnectionState.Connecting, "Agent Communication — Підключення…", false)]
    [InlineData(ConnectionState.Failed, "Agent Communication — Немає зв'язку", false)]
    [InlineData(ConnectionState.NoKey, "Agent Communication — Потрібен вхід", false)]
    [InlineData(ConnectionState.WaitingForQrScan, "Agent Communication — Потрібен вхід", false)]
    [InlineData(ConnectionState.WaitingForPassword, "Agent Communication — Потрібен вхід", false)]
    public async Task ToolTip_ShowsState(ConnectionState state, string expectedText, bool canPause)
    {
        TrayViewModel tray = _desktop.Tray;

        await _desktop.OpenAsync(state);

        Assert.Equal(expectedText, tray.ToolTipText);
        Assert.Equal(canPause, tray.CanPauseForAll);
    }

    [Fact(DisplayName = "Процес не відповідає: «Немає зв'язку», пауза недоступна")]
    public async Task ToolTip_WhenHostIsUnavailable()
    {
        TrayViewModel tray = _desktop.Tray;
        await _desktop.OpenAsync(ConnectionState.Connected);
        _desktop.SetHostUnavailable("Фоновий процес не запустився.");

        await _desktop.Monitor.FetchAsync(CancellationToken.None);

        Assert.Equal("Agent Communication — Немає зв'язку", tray.ToolTipText);
        Assert.False(tray.CanPauseForAll);
    }

    [Fact(DisplayName = "Пауза зі значка й пауза у вікні показують той самий стан")]
    public async Task PauseForAll_IsSharedWithWindow()
    {
        TrayViewModel tray = _desktop.Tray;
        await _desktop.OpenAsync(ConnectionState.Connected);
        _desktop.Navigator.OpenAccount();
        AccountPageViewModel page = _desktop.GetPage<AccountPageViewModel>();
        ProjectSummary[] pausedProjects = [.. Samples.Projects.Select(project => project with { IsPaused = true })];
        _desktop.SetProjects(pausedProjects);

        tray.PauseForAll.Value = true;

        await _desktop.Host.Received(1).UpdatePauseForAllAsync(true, Arg.Any<CancellationToken>());
        Assert.True(page.PauseForAll.Value);
        Assert.Equal("Agent Communication — На паузі", tray.ToolTipText);
    }

    [Fact(DisplayName = "Пауза не збереглася: позначка повертається, а причина лишається до відкриття вікна")]
    public async Task PauseForAll_WhenFailed_ShowsReason()
    {
        const string reason = "Не вдалося зберегти.";
        DomainException exception = new(ErrorCode.HostUnavailable, reason);
        TrayViewModel tray = _desktop.Tray;
        await _desktop.OpenAsync(ConnectionState.Connected);
        _desktop.Host.UpdatePauseForAllAsync(true, Arg.Any<CancellationToken>()).Returns(ValueTask.FromException(exception));

        tray.PauseForAll.Value = true;
        string? shownReason = tray.ErrorText;
        tray.ClearError();

        Assert.False(tray.PauseForAll.Value);
        Assert.Equal(reason, shownReason);
        Assert.Null(tray.ErrorText);
    }

    public void Dispose() => _desktop.Dispose();
}
