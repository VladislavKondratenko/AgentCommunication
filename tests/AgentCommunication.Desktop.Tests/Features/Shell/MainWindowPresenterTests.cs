using AgentCommunication.Desktop.Features.Login.Answers;
using AgentCommunication.Desktop.Features.Login.ApiKeys;
using AgentCommunication.Desktop.Features.Login.QrCodes;
using AgentCommunication.Desktop.Features.Shared.Dialogs;
using AgentCommunication.Desktop.Features.Shared.Hosting;
using AgentCommunication.Desktop.Features.Shell;
using AgentCommunication.Desktop.Tests.Mocks;
using AgentCommunication.Domain.Connection;
using Avalonia.Controls;
using NSubstitute;
using Xunit;

namespace AgentCommunication.Desktop.Tests.Features.Shell;

public sealed class MainWindowPresenterTests
{
    [Fact(DisplayName = "Закрите вікно ховається, опитування рідшає; відкриття повертає його зі свіжим станом")]
    public async Task Close_WhenTrayIsAvailable_HidesWindow()
    {
        await HeadlessApp.RunAsync(async () =>
        {
            using DesktopFixture desktop = new();
            MainWindow window = await OpenWindowAsync(desktop, ConnectionState.Connected);

            window.Close();
            bool isHidden = window.IsVisible is false;
            PollPace trayPace = desktop.Monitor.Pace;
            desktop.Host.ClearReceivedCalls();
            desktop.Presenter.Open();

            Assert.True(isHidden);
            Assert.Equal(PollPace.Tray, trayPace);
            Assert.True(window.IsVisible);
            Assert.Equal(PollPace.Window, desktop.Monitor.Pace);
            await desktop.Host.Received(1).GetConnectionAsync(Arg.Any<CancellationToken>());
            Assert.Same(desktop.Workspace, desktop.Shell.Content);
        });
    }

    [Fact(DisplayName = "Без трею вікно закривається по-справжньому")]
    public async Task Close_WhenTrayIsMissing_ClosesWindow()
    {
        await HeadlessApp.RunAsync(async () =>
        {
            using DesktopFixture desktop = new();
            desktop.TrayIcon.IsAvailable.Returns(false);
            MainWindow window = await OpenWindowAsync(desktop, ConnectionState.Connected);
            bool isClosed = false;
            window.Closed += (_, _) => isClosed = true;

            window.Close();

            Assert.True(isClosed);
        });
    }

    [Fact(DisplayName = "Закриття не з кнопки вікна не затримується: інакше не завершилися б ні програма, ні система")]
    public async Task Close_WhenReasonIsNotWindow_ClosesWindow()
    {
        await HeadlessApp.RunAsync(() =>
        {
            using DesktopFixture desktop = new();
            Window owner = new();
            MainWindow window = new() { DataContext = desktop.Shell };
            desktop.Presenter.Track(window);
            owner.Show();
            window.Show(owner);
            bool isClosed = false;
            window.Closed += (_, _) => isClosed = true;

            owner.Close();

            Assert.True(isClosed);
            return Task.CompletedTask;
        });
    }

    [Fact(DisplayName = "Питання, відкрите під час закриття вікна, означає «ні»")]
    public async Task Close_WhenDialogIsOpen_DeclinesIt()
    {
        await HeadlessApp.RunAsync(async () =>
        {
            using DesktopFixture desktop = new();
            MainWindow window = await OpenWindowAsync(desktop, ConnectionState.Connected);
            ConfirmationWindow dialog = new();
            Task<bool> answer = dialog.ShowDialog<bool>(window);

            window.Close();
            bool isConfirmed = await answer;

            Assert.False(isConfirmed);
            Assert.False(window.IsVisible);
        });
    }

    [Theory(DisplayName = "Введений код чи пароль не переживає приховування вікна")]
    [InlineData(ConnectionState.WaitingForCode)]
    [InlineData(ConnectionState.WaitingForPassword)]
    public async Task Close_ClearsAnswer(ConnectionState state)
    {
        await HeadlessApp.RunAsync(async () =>
        {
            using DesktopFixture desktop = new();
            MainWindow window = await OpenWindowAsync(desktop, state);
            desktop.GetStep<AnswerStepViewModel>().Answer = "12345";

            window.Close();
            bool isStepGone = desktop.Login.Step is not AnswerStepViewModel;
            desktop.Presenter.Open();
            string answer = desktop.GetStep<AnswerStepViewModel>().Answer;

            Assert.True(isStepGone);
            Assert.Empty(answer);
        });
    }

    [Fact(DisplayName = "Введений ключ не переживає приховування вікна")]
    public async Task Close_ClearsKey()
    {
        await HeadlessApp.RunAsync(async () =>
        {
            using DesktopFixture desktop = new();
            MainWindow window = await OpenWindowAsync(desktop, ConnectionState.NoKey);
            desktop.GetStep<KeyStepViewModel>().ApiHash = Samples.ApiHash;

            window.Close();
            desktop.Presenter.Open();
            string apiHash = desktop.GetStep<KeyStepViewModel>().ApiHash;

            Assert.Empty(apiHash);
        });
    }

    [Fact(DisplayName = "QR-код зникає зі схованого вікна, і опитування з трею його не повертає")]
    public async Task Close_RemovesQrCode()
    {
        await HeadlessApp.RunAsync(async () =>
        {
            using DesktopFixture desktop = new();
            MainWindow window = await OpenWindowAsync(desktop, ConnectionState.WaitingForQrScan);

            window.Close();
            await desktop.Monitor.FetchAsync(CancellationToken.None);
            bool isCodeGone = desktop.Login.Step is not QrStepViewModel;
            desktop.Presenter.Open();
            QrMatrix? matrix = desktop.GetStep<QrStepViewModel>().Matrix;

            Assert.True(isCodeGone);
            Assert.NotNull(matrix);
        });
    }

    private static async ValueTask<MainWindow> OpenWindowAsync(DesktopFixture desktop, ConnectionState state)
    {
        await desktop.OpenAsync(state);
        MainWindow window = new() { DataContext = desktop.Shell };
        desktop.Presenter.Track(window);
        window.Show();
        return window;
    }
}
