using AgentCommunication.Desktop.Features.Shared.Dialogs;
using AgentCommunication.Desktop.Features.Shell;
using AgentCommunication.Desktop.Resources;
using AgentCommunication.Desktop.Tests.Mocks;
using AgentCommunication.Domain.Connection;
using AgentCommunication.Protocol.Languages;
using Avalonia;
using Avalonia.Styling;
using Avalonia.Threading;
using Xunit;

namespace AgentCommunication.Desktop.Tests.Screens;

public sealed class ScreenTests
{
    private const string GroupConversionName = "GroupConversionConfirmation";

    public static TheoryData<ScreenKind, LanguageChoice, bool> ListScreens()
    {
        TheoryData<ScreenKind, LanguageChoice, bool> screens = [];
        foreach (ScreenKind screen in Enum.GetValues<ScreenKind>().Where(kind => kind != ScreenKind.None))
        {
            screens.Add(screen, LanguageChoice.Ukrainian, false);
            screens.Add(screen, LanguageChoice.Ukrainian, true);
            screens.Add(screen, LanguageChoice.English, false);
            screens.Add(screen, LanguageChoice.English, true);
        }

        return screens;
    }

    [Theory(DisplayName = "Екран відкривається обома мовами й темами, жоден напис не обрізано")]
    [MemberData(nameof(ListScreens))]
    public async Task OpenScreen_ShowsWholeTexts(ScreenKind screen, LanguageChoice language, bool isDark)
    {
        await HeadlessApp.RunAsync(async () =>
        {
            using DesktopFixture desktop = new();
            await desktop.Languages.SelectAsync(language, CancellationToken.None);
            desktop.Languages.Activate();
            SetTheme(isDark);

            await ScreenOpener.OpenAsync(desktop, screen);
            MainWindow window = desktop.BuildWindow();
            window.Show();
            Dispatcher.UIThread.RunJobs();
            string screenName = screen.ToString();
            ScreenShots.Save(window, FormatName(screenName, language, isDark));

            Assert.Empty(TextFit.FindCutTexts(window));
            window.Close();
        });
    }

    [Theory(DisplayName = "Сторінка проєкту вміщає написи й у найменшому вікні")]
    [InlineData(ScreenKind.Project, LanguageChoice.Ukrainian, false)]
    [InlineData(ScreenKind.Project, LanguageChoice.English, false)]
    [InlineData(ScreenKind.Project, LanguageChoice.Ukrainian, true)]
    [InlineData(ScreenKind.ProjectOrchestrator, LanguageChoice.Ukrainian, false)]
    [InlineData(ScreenKind.ProjectOrchestrator, LanguageChoice.English, false)]
    [InlineData(ScreenKind.ProjectOrchestratorClosed, LanguageChoice.Ukrainian, false)]
    [InlineData(ScreenKind.ProjectOrchestratorClosed, LanguageChoice.English, false)]
    public async Task OpenProject_WhenWindowIsSmallest_ShowsWholeTexts(ScreenKind screen, LanguageChoice language, bool isDark)
    {
        await HeadlessApp.RunAsync(async () =>
        {
            using DesktopFixture desktop = new();
            await desktop.Languages.SelectAsync(language, CancellationToken.None);
            desktop.Languages.Activate();
            SetTheme(isDark);

            await ScreenOpener.OpenAsync(desktop, screen);
            MainWindow window = desktop.BuildWindow();
            window.Width = window.MinWidth;
            window.Height = window.MinHeight;
            window.Show();
            Dispatcher.UIThread.RunJobs();
            string screenName = $"{screen}Smallest";
            ScreenShots.Save(window, FormatName(screenName, language, isDark));

            Assert.Empty(TextFit.FindCutTexts(window));
            window.Close();
        });
    }

    [Theory(DisplayName = "Вікно підтвердження відкривається обома мовами й темами")]
    [InlineData(false, LanguageChoice.Ukrainian, false)]
    [InlineData(false, LanguageChoice.Ukrainian, true)]
    [InlineData(false, LanguageChoice.English, false)]
    [InlineData(false, LanguageChoice.English, true)]
    [InlineData(true, LanguageChoice.Ukrainian, false)]
    [InlineData(true, LanguageChoice.Ukrainian, true)]
    [InlineData(true, LanguageChoice.English, false)]
    [InlineData(true, LanguageChoice.English, true)]
    public async Task OpenConfirmation_ShowsWholeTexts(bool isGroupConversion, LanguageChoice language, bool isDark)
    {
        await HeadlessApp.RunAsync(async () =>
        {
            using DesktopFixture desktop = new();
            await desktop.Languages.SelectAsync(language, CancellationToken.None);
            desktop.Languages.Activate();
            SetTheme(isDark);
            ConfirmationRequest request = isGroupConversion ? BuildGroupConversionRequest() : BuildKeyRequest();
            string screenName = isGroupConversion ? GroupConversionName : nameof(ConfirmationWindow);

            ConfirmationWindow window = new() { DataContext = request };
            desktop.Frame.Apply(window, window.TopBar);
            window.Show();
            Dispatcher.UIThread.RunJobs();
            ScreenShots.Save(window, FormatName(screenName, language, isDark));

            Assert.Empty(TextFit.FindCutTexts(window));
            window.Close();
        });
    }

    private static ConfirmationRequest BuildKeyRequest()
    {
        return new()
        {
            Title = Texts.ReplaceKeyConfirmTitle,
            Text = Texts.ReplaceKeyConfirmText,
            ActionText = Texts.ReplaceKey,
        };
    }

    private static ConfirmationRequest BuildGroupConversionRequest()
    {
        GroupSummary group = Samples.Groups.Single(sample => sample.Id == Samples.BasicGroupId);
        return new()
        {
            Title = Texts.FormatGroupConversionConfirmTitle(group.Title),
            Text = Texts.GroupConversionConfirmText,
            ActionText = Texts.GroupConvert,
        };
    }

    private static void SetTheme(bool isDark)
    {
        Application application = Application.Current ?? throw new InvalidOperationException("Застосунок не запущено.");
        application.RequestedThemeVariant = isDark ? ThemeVariant.Dark : ThemeVariant.Light;
    }

    private static string FormatName(string screen, LanguageChoice language, bool isDark)
    {
        string theme = isDark ? "dark" : "light";
        return $"{screen}-{language}-{theme}";
    }
}
