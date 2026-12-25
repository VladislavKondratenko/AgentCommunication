using AgentCommunication.Desktop.Features.Login;
using AgentCommunication.Desktop.Features.Login.ApiKeys;
using AgentCommunication.Desktop.Features.Login.QrCodes;
using AgentCommunication.Desktop.Features.Projects.Details;
using AgentCommunication.Desktop.Features.Shell;
using AgentCommunication.Desktop.Tests.Mocks;
using AgentCommunication.Domain.Connection;
using AgentCommunication.Domain.Projects;
using Xunit;

namespace AgentCommunication.Desktop.Tests.Features.Shell;

public sealed class ShellViewModelTests : IDisposable
{
    private readonly DesktopFixture _desktop = new();

    [Fact(DisplayName = "Процес не відповідає: причина й повторна спроба, яка повертає вікно")]
    public async Task TryAgain_WhenHostReturns_OpensWorkspace()
    {
        const string reason = "Фоновий процес не запустився.";
        ShellViewModel shell = _desktop.Shell;
        _desktop.SetHostUnavailable(reason);
        await _desktop.Monitor.FetchAsync(CancellationToken.None);
        UnavailableViewModel unavailable = Assert.IsType<UnavailableViewModel>(shell.Content);
        string? shownReason = unavailable.ErrorText;

        _desktop.SetStatus(Samples.BuildStatus(ConnectionState.Connected));
        await unavailable.TryAgainCommand.ExecuteAsync(CancellationToken.None);

        Assert.Equal(reason, shownReason);
        Assert.Same(_desktop.Workspace, shell.Content);
    }

    [Theory(DisplayName = "Обрив зв'язку не викидає з відкритого проєкту й не ховає список")]
    [InlineData(ConnectionState.Connecting)]
    [InlineData(ConnectionState.Failed)]
    public async Task Refresh_WhenInterrupted_KeepsPage(ConnectionState state)
    {
        await _desktop.OpenAsync(ConnectionState.Connected);
        object? page = _desktop.Workspace.Page;

        await _desktop.OpenAsync(state);

        Assert.Same(_desktop.Workspace, _desktop.Shell.Content);
        Assert.Same(page, _desktop.Workspace.Page);
        Assert.True(_desktop.Workspace.IsDisconnected);
        Assert.Equal(Samples.Projects.Count, _desktop.Workspace.Projects.Count);
    }

    [Fact(DisplayName = "На старті без зв'язку — екран помилки з новим входом")]
    public async Task Refresh_WhenFailedAtStart_OpensFailedStep()
    {
        await _desktop.OpenAsync(ConnectionState.Failed);

        Assert.IsType<FailedStepViewModel>(_desktop.Login.Step);
    }

    [Fact(DisplayName = "«Назад» із QR-коду відкриває ключ, звідти можна повернутися")]
    public async Task Return_FromQrCode_OpensKey()
    {
        await _desktop.OpenAsync(ConnectionState.WaitingForQrScan);

        _desktop.GetStep<QrStepViewModel>().ReturnCommand.Execute(null);
        KeyStepViewModel keyStep = _desktop.GetStep<KeyStepViewModel>();
        bool canReturn = keyStep.CanReturn;
        keyStep.ReturnCommand.Execute(null);

        Assert.True(canReturn);
        Assert.IsType<QrStepViewModel>(_desktop.Login.Step);
    }

    [Fact(DisplayName = "Опитування оновлює витрату у відкритому проєкті, не перебудовуючи сторінки")]
    public async Task Refresh_UpdatesOpenProject()
    {
        const int sentToday = 15;
        await _desktop.OpenAsync(ConnectionState.Connected);
        ProjectPageViewModel page = _desktop.GetPage<ProjectPageViewModel>();
        ProjectSummary updatedProject = Samples.Projects[0] with { SentToday = sentToday };
        _desktop.SetProjects(updatedProject);

        await _desktop.Monitor.FetchAsync(CancellationToken.None);

        Assert.Same(page, _desktop.Workspace.Page);
        Assert.Equal(sentToday, page.Usage.SentCount);
    }

    public void Dispose() => _desktop.Dispose();
}
