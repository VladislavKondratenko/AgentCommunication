using AgentCommunication.Desktop.Features.Shared.Dialogs;
using AgentCommunication.Desktop.Features.Shared.Frames;
using AgentCommunication.Desktop.Features.Shell;
using AgentCommunication.Desktop.Tests.Mocks;
using AgentCommunication.Domain.Connection;
using AgentCommunication.Protocol.Languages;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Chrome;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using NSubstitute;
using Xunit;

namespace AgentCommunication.Desktop.Tests.Features.Shared.Frames;

public sealed class WindowFrameTests
{
    private const string SideClass = "side";

    [Fact(DisplayName = "Кнопки згортають, розгортають і відновлюють вікно")]
    public async Task Buttons_ChangeWindowState()
    {
        await HeadlessApp.RunAsync(async () =>
        {
            using DesktopFixture desktop = new();
            MainWindow window = await OpenWindowAsync(desktop);

            SendClick(window, window.TopBar.MaximizeButton);
            WindowState maximized = window.WindowState;
            bool isMaximizeHidden = window.TopBar.MaximizeButton.IsVisible is false;
            SendClick(window, window.TopBar.RestoreButton);
            WindowState restored = window.WindowState;
            bool isRestoreHidden = window.TopBar.RestoreButton.IsVisible is false;
            SendClick(window, window.TopBar.MinimizeButton);

            Assert.Equal(WindowState.Maximized, maximized);
            Assert.True(isMaximizeHidden);
            Assert.Equal(WindowState.Normal, restored);
            Assert.True(isRestoreHidden);
            Assert.Equal(WindowState.Minimized, window.WindowState);
        });
    }

    [Fact(DisplayName = "Кнопка закриття робить те саме, що й рідна: вікно ховається у трей")]
    public async Task CloseButton_HidesWindowToTray()
    {
        await HeadlessApp.RunAsync(async () =>
        {
            using DesktopFixture desktop = new();
            MainWindow window = await OpenWindowAsync(desktop);
            desktop.Presenter.Track(window);
            bool isClosed = false;
            window.Closed += (_, _) => isClosed = true;

            SendClick(window, window.TopBar.CloseButton);

            Assert.False(window.IsVisible);
            Assert.False(isClosed);
        });
    }

    [Fact(DisplayName = "Смуга й кнопки мають ролі, за якими система тягне вікно й показує розкладки")]
    public async Task Apply_SetsElementRoles()
    {
        await HeadlessApp.RunAsync(async () =>
        {
            using DesktopFixture desktop = new();
            MainWindow window = await OpenWindowAsync(desktop);
            TitleBar titleBar = window.TopBar;

            Assert.True(window.ExtendClientAreaToDecorationsHint);
            Assert.Equal(TitleBar.StripHeight, window.ExtendClientAreaTitleBarHeightHint);
            Assert.Equal(TitleBarDecorations.None, WindowDrawnDecorations.GetTitleBarDecorations(window));
            Assert.Equal(WindowDecorationsElementRole.TitleBar, WindowDecorationProperties.GetElementRole(titleBar.DragStrip));
            Assert.Equal(WindowDecorationsElementRole.MinimizeButton, WindowDecorationProperties.GetElementRole(titleBar.MinimizeButton));
            Assert.Equal(WindowDecorationsElementRole.MaximizeButton, WindowDecorationProperties.GetElementRole(titleBar.MaximizeButton));
            Assert.Equal(WindowDecorationsElementRole.MaximizeButton, WindowDecorationProperties.GetElementRole(titleBar.RestoreButton));
            Assert.Equal(WindowDecorationsElementRole.CloseButton, WindowDecorationProperties.GetElementRole(titleBar.CloseButton));
            window.Close();
        });
    }

    [Fact(DisplayName = "macOS: своїх кнопок немає, бічна панель починається під рідними, а на весь екран відступу немає")]
    public async Task Apply_WhenButtonsAreNative()
    {
        const double fullScreenPadding = 16;
        await HeadlessApp.RunAsync(async () =>
        {
            using DesktopFixture desktop = new();
            desktop.Platform.HasNativeButtons.Returns(true);
            MainWindow window = await OpenWindowAsync(desktop);
            Border side = window.GetVisualDescendants().OfType<Border>().Single(border => border.Classes.Contains(SideClass));

            bool hasButtons = window.TopBar.Buttons.IsEffectivelyVisible;
            bool hasDragStrip = window.TopBar.DragStrip.IsEffectivelyVisible;
            double padding = side.Padding.Top;
            window.WindowState = WindowState.FullScreen;
            Dispatcher.UIThread.RunJobs();

            Assert.False(hasButtons);
            Assert.True(hasDragStrip);
            Assert.True(padding > TitleBar.StripHeight);
            Assert.Equal(fullScreenPadding, side.Padding.Top);
            Assert.False(window.TopBar.IsVisible);
            window.Close();
        });
    }

    [Fact(DisplayName = "У вікні підтвердження лишається тільки кнопка закриття, і вона означає «ні»")]
    public async Task Dialog_HasOnlyCloseButton()
    {
        await HeadlessApp.RunAsync(async () =>
        {
            using DesktopFixture desktop = new();
            MainWindow owner = await OpenWindowAsync(desktop);
            ConfirmationWindow dialog = new();
            desktop.Frame.Apply(dialog, dialog.TopBar);
            Task<bool> answer = dialog.ShowDialog<bool>(owner);
            Dispatcher.UIThread.RunJobs();
            bool hasOtherButtons = dialog.TopBar.MinimizeButton.IsVisible
                || dialog.TopBar.MaximizeButton.IsVisible
                || dialog.TopBar.RestoreButton.IsVisible;

            SendClick(dialog, dialog.TopBar.CloseButton);
            bool isConfirmed = await answer;

            Assert.False(hasOtherButtons);
            Assert.False(isConfirmed);
            owner.Close();
        });
    }

    [Fact(DisplayName = "Підписи кнопок міняються разом із мовою")]
    public async Task ButtonNames_FollowLanguage()
    {
        const string ukrainianName = "Закрити";
        const string englishName = "Close";
        await HeadlessApp.RunAsync(async () =>
        {
            using DesktopFixture desktop = new();
            MainWindow window = await OpenWindowAsync(desktop);
            string? before = AutomationProperties.GetName(window.TopBar.CloseButton);

            await desktop.Languages.SelectAsync(LanguageChoice.English, CancellationToken.None);
            Dispatcher.UIThread.RunJobs();
            string? after = AutomationProperties.GetName(window.TopBar.CloseButton);

            Assert.Equal(ukrainianName, before);
            Assert.Equal(englishName, after);
            Assert.Equal(englishName, ToolTip.GetTip(window.TopBar.CloseButton));
            window.Close();
        });
    }

    private static async ValueTask<MainWindow> OpenWindowAsync(DesktopFixture desktop)
    {
        await desktop.OpenAsync(ConnectionState.Connected);
        MainWindow window = desktop.BuildWindow();
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    // Справжнім вказівником: так перевіряється й те, що кнопку нічого не перекриває.
    private static void SendClick(Window window, Button button)
    {
        Point center = new(button.Bounds.Width / 2, button.Bounds.Height / 2);
        Point point = button.TranslatePoint(center, window) ?? throw new InvalidOperationException("Кнопка поза вікном.");
        window.MouseMove(point, RawInputModifiers.None);
        window.MouseDown(point, MouseButton.Left, RawInputModifiers.None);
        window.MouseUp(point, MouseButton.Left, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
    }
}
