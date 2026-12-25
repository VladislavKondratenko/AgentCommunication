using AgentCommunication.Desktop.Features.Account;
using AgentCommunication.Desktop.Features.Login.ApiKeys;
using AgentCommunication.Desktop.Features.Shared.Themes;
using AgentCommunication.Desktop.Features.Shell;
using AgentCommunication.Desktop.Tests.Mocks;
using AgentCommunication.Domain.Connection;
using Avalonia;
using Avalonia.Styling;
using Avalonia.Threading;
using Xunit;

namespace AgentCommunication.Desktop.Tests.Features.Shared.Themes;

public sealed class ThemePickerTests
{
    [Fact(DisplayName = "Тема міняється у відкритому вікні одразу й зберігається; «як у системі» повертає вибір системі")]
    public async Task Select_ChangesOpenWindow()
    {
        await HeadlessApp.RunAsync(async () =>
        {
            using DesktopFixture desktop = new();
            await desktop.OpenAsync(ConnectionState.Connected);
            desktop.Navigator.OpenAccount();
            ThemePickerViewModel picker = desktop.GetPage<AccountPageViewModel>().ThemePicker;
            MainWindow window = desktop.BuildWindow();
            window.Show();

            Select(picker, ThemeChoice.Dark);
            ThemeVariant dark = window.ActualThemeVariant;
            ThemeChoice savedChoice = desktop.Theme.Choice;
            Select(picker, ThemeChoice.Light);
            ThemeVariant light = window.ActualThemeVariant;
            Select(picker, ThemeChoice.System);
            ThemeVariant? requested = Application.Current?.RequestedThemeVariant;

            Assert.Equal(ThemeVariant.Dark, dark);
            Assert.Equal(ThemeChoice.Dark, savedChoice);
            Assert.Equal(ThemeVariant.Light, light);
            Assert.Equal(ThemeVariant.Default, requested);
            window.Close();
        });
    }

    [Fact(DisplayName = "Збережена тема діє ще до появи вікна")]
    public async Task Activate_AppliesSavedTheme()
    {
        await HeadlessApp.RunAsync(async () =>
        {
            using DesktopFixture desktop = new();
            await desktop.Theme.UpdateAsync(ThemeChoice.Dark, CancellationToken.None);

            desktop.Themes.Activate();
            MainWindow window = desktop.BuildWindow();

            Assert.Equal(ThemeVariant.Dark, window.ActualThemeVariant);
        });
    }

    [Fact(DisplayName = "Тема, вибрана на вході, така сама й на сторінці облікового запису")]
    public async Task Select_IsSharedByScreens()
    {
        await HeadlessApp.RunAsync(async () =>
        {
            using DesktopFixture desktop = new();
            await desktop.OpenAsync(ConnectionState.NoKey);
            ThemePickerViewModel loginPicker = desktop.GetStep<KeyStepViewModel>().ThemePicker;
            Select(loginPicker, ThemeChoice.Dark);

            await desktop.OpenAsync(ConnectionState.Connected);
            desktop.Navigator.OpenAccount();
            ThemeOption? option = desktop.GetPage<AccountPageViewModel>().ThemePicker.SelectedOption;

            Assert.Equal(ThemeChoice.Dark, option?.Choice);
        });
    }

    [Fact(DisplayName = "Не вдалося зберегти: вибір повертається до чинної теми")]
    public async Task Select_WhenSaveFails_ReturnsToCurrent()
    {
        await HeadlessApp.RunAsync(async () =>
        {
            using DesktopFixture desktop = new();
            desktop.Theme.Failure = new IOException();
            await desktop.OpenAsync(ConnectionState.NoKey);
            ThemePickerViewModel picker = desktop.GetStep<KeyStepViewModel>().ThemePicker;

            Select(picker, ThemeChoice.Dark);

            Assert.Equal(ThemeChoice.System, picker.SelectedOption?.Choice);
            Assert.NotNull(picker.ErrorText);
        });
    }

    private static void Select(ThemePickerViewModel picker, ThemeChoice choice)
    {
        picker.SelectedOption = picker.Options.Single(option => option.Choice == choice);
        Dispatcher.UIThread.RunJobs();
    }
}
