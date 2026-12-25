using AgentCommunication.Desktop.Features.Shared.Frames;
using AgentCommunication.Desktop.Features.Shell;
using AgentCommunication.Desktop.Resources;
using AgentCommunication.Desktop.Tests.Mocks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using NSubstitute;
using Xunit;

namespace AgentCommunication.Desktop.Tests.Screens;

public sealed class FrameTests
{
    private const string PillClass = "pill";

    [Theory(DisplayName = "Під смугою заголовка немає ні кнопок, ні полів, ні значка стану — навіть у найменшому вікні")]
    [InlineData(ScreenKind.Project, false)]
    [InlineData(ScreenKind.Project, true)]
    [InlineData(ScreenKind.Account, false)]
    [InlineData(ScreenKind.Account, true)]
    [InlineData(ScreenKind.Key, false)]
    [InlineData(ScreenKind.Key, true)]
    [InlineData(ScreenKind.KeyReplacement, false)]
    [InlineData(ScreenKind.QrCode, false)]
    [InlineData(ScreenKind.Unavailable, false)]
    [InlineData(ScreenKind.Empty, true)]
    [InlineData(ScreenKind.UpdateAvailable, false)]
    public async Task OpenSmallest_KeepsStripFree(ScreenKind screen, bool hasNativeButtons)
    {
        await HeadlessApp.RunAsync(async () =>
        {
            using DesktopFixture desktop = new();
            desktop.Platform.HasNativeButtons.Returns(hasNativeButtons);
            await ScreenOpener.OpenAsync(desktop, screen);
            MainWindow window = desktop.BuildWindow();
            window.Width = window.MinWidth;
            window.Height = window.MinHeight;
            window.Show();
            Dispatcher.UIThread.RunJobs();
            string system = hasNativeButtons ? "mac" : "windows";
            ScreenShots.Save(window, $"Frame-{screen}-{system}-smallest");

            Assert.Empty(FindCovered(window));
            Assert.Empty(TextFit.FindCutTexts(window));
            window.Close();
        });
    }

    [Theory(DisplayName = "macOS: екрани відкриваються в обох темах")]
    [InlineData(ScreenKind.Project, false)]
    [InlineData(ScreenKind.Project, true)]
    [InlineData(ScreenKind.Account, false)]
    [InlineData(ScreenKind.Key, true)]
    public async Task OpenOnMac_ShowsWholeTexts(ScreenKind screen, bool isDark)
    {
        await HeadlessApp.RunAsync(async () =>
        {
            using DesktopFixture desktop = new();
            desktop.Platform.HasNativeButtons.Returns(true);
            SetTheme(isDark);
            await ScreenOpener.OpenAsync(desktop, screen);
            MainWindow window = desktop.BuildWindow();
            window.Show();
            Dispatcher.UIThread.RunJobs();
            string theme = isDark ? "dark" : "light";
            ScreenShots.Save(window, $"Frame-{screen}-mac-{theme}");

            Assert.Empty(TextFit.FindCutTexts(window));
            window.Close();
        });
    }

    [Theory(DisplayName = "Кнопка закриття під вказівником червоніє в обох темах")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task HoverClose_UsesDangerColor(bool isDark)
    {
        const string dangerKey = "DangerBrush";
        await HeadlessApp.RunAsync(async () =>
        {
            using DesktopFixture desktop = new();
            SetTheme(isDark);
            await ScreenOpener.OpenAsync(desktop, ScreenKind.Project);
            MainWindow window = desktop.BuildWindow();
            window.Show();
            Dispatcher.UIThread.RunJobs();
            object? expected = window.FindResource(window.ActualThemeVariant, dangerKey);
            Button button = window.TopBar.CloseButton;
            Point corner = button.TranslatePoint(new(1, 1), window) ?? throw new InvalidOperationException("Кнопка поза вікном.");

            window.MouseMove(corner, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            string theme = isDark ? "dark" : "light";
            ScreenShots.Save(window, $"Frame-HoverClose-{theme}");

            Assert.NotNull(expected);
            Assert.Same(expected, button.Background);
            window.Close();
        });
    }

    [Fact(DisplayName = "Назва вікна — двома словами")]
    public async Task Title_IsProductName()
    {
        const string expected = "Agent Communication";
        await HeadlessApp.RunAsync(() =>
        {
            using DesktopFixture desktop = new();

            MainWindow window = desktop.BuildWindow();

            Assert.Equal(expected, window.Title);
            Assert.Equal(expected, Application.Current?.Name);
            Assert.Equal(expected, Product.Name);
            return Task.CompletedTask;
        });
    }

    private static IReadOnlyList<string> FindCovered(MainWindow window)
    {
        return
        [
            .. window.GetVisualDescendants()
                .OfType<Control>()
                .Where(control => control.IsEffectivelyVisible && window.TopBar.IsVisualAncestorOf(control) is false)
                .Where(control => control is Button or TextBox or ComboBox || control.Classes.Contains(PillClass))
                .Where(control => control.TranslatePoint(default, window)?.Y < TitleBar.StripHeight)
                .Select(control => control.ToString() ?? string.Empty),
        ];
    }

    private static void SetTheme(bool isDark)
    {
        Application application = Application.Current ?? throw new InvalidOperationException("Застосунок не запущено.");
        application.RequestedThemeVariant = isDark ? ThemeVariant.Dark : ThemeVariant.Light;
    }
}
