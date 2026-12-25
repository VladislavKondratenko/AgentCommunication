using AgentCommunication.Desktop.Features.Tray;
using AgentCommunication.Desktop.Tests.Mocks;
using AgentCommunication.Domain.Connection;
using AgentCommunication.Protocol.Languages;
using Avalonia.Controls;
using Avalonia.Controls.Platform;
using Avalonia.Threading;
using NSubstitute;
using Xunit;

namespace AgentCommunication.Desktop.Tests.Features.Tray;

public sealed class TrayMenuTests
{
    private const int OpenIndex = 0;
    private const int PauseIndex = 1;
    private const int ExitIndex = 2;

    [Fact(DisplayName = "Зміна мови одразу міняє пункти меню")]
    public async Task SelectLanguage_UpdatesMenu()
    {
        await HeadlessApp.RunAsync(async () =>
        {
            string[] expectedUkrainian = ["Відкрити", "Пауза для всіх проєктів", "Вийти (агенти працюють далі)"];
            string[] expectedEnglish = ["Open", "Pause all projects", "Quit (agents keep working)"];
            using DesktopFixture desktop = new();
            TrayMenu menu = new(desktop.Tray);
            string?[] ukrainian = [.. ListItems(menu).Select(item => item.Header)];

            await desktop.Languages.SelectAsync(LanguageChoice.English, CancellationToken.None);
            string?[] english = [.. ListItems(menu).Select(item => item.Header)];

            Assert.Equal(expectedUkrainian, ukrainian);
            Assert.Equal(expectedEnglish, english);
        });
    }

    [Fact(DisplayName = "Пауза вмикається одним натисканням, навіть коли меню саме перемикає позначку")]
    public async Task ClickPause_KeepsModelState()
    {
        await HeadlessApp.RunAsync(async () =>
        {
            using DesktopFixture desktop = new();
            TrayMenu menu = new(desktop.Tray);
            await desktop.OpenAsync(ConnectionState.Connected);
            NativeMenuItem pauseItem = ListItems(menu)[PauseIndex];
            TaskCompletionSource saving = new();
            desktop.Host.UpdatePauseForAllAsync(true, Arg.Any<CancellationToken>()).Returns(new ValueTask(saving.Task));

            RaiseClick(pauseItem);
            pauseItem.IsChecked = pauseItem.IsChecked is false;
            Dispatcher.UIThread.RunJobs();

            Assert.True(pauseItem.IsEnabled);
            Assert.True(pauseItem.IsChecked);
            await desktop.Host.Received(1).UpdatePauseForAllAsync(true, Arg.Any<CancellationToken>());
            saving.SetResult();
        });
    }

    [Fact(DisplayName = "«Відкрити» і «Вийти» передають прохання далі, без входу пауза неактивна")]
    public async Task Click_RaisesRequests()
    {
        await HeadlessApp.RunAsync(async () =>
        {
            using DesktopFixture desktop = new();
            TrayMenu menu = new(desktop.Tray);
            await desktop.OpenAsync(ConnectionState.NoKey);
            IReadOnlyList<NativeMenuItem> items = ListItems(menu);
            List<string> requests = [];
            menu.OpenRequested += (_, _) => requests.Add(nameof(menu.OpenRequested));
            menu.ExitRequested += (_, _) => requests.Add(nameof(menu.ExitRequested));
            string[] expectedRequests = [nameof(menu.OpenRequested), nameof(menu.ExitRequested)];

            RaiseClick(items[OpenIndex]);
            RaiseClick(items[ExitIndex]);

            Assert.Equal(expectedRequests, requests);
            Assert.False(items[PauseIndex].IsEnabled);
        });
    }

    private static IReadOnlyList<NativeMenuItem> ListItems(TrayMenu menu)
    {
        IEnumerable<NativeMenuItem> items = menu.Menu.Items.OfType<NativeMenuItem>();
        return [.. items.Where(item => item is { IsVisible: true } and not NativeMenuItemSeparator)];
    }

    private static void RaiseClick(NativeMenuItem item)
    {
        INativeMenuItemExporterEventsImplBridge bridge = item;
        bridge.RaiseClicked();
    }
}
