using AgentCommunication.Desktop.Features.Account;
using AgentCommunication.Desktop.Features.Login;
using AgentCommunication.Desktop.Features.Login.Answers;
using AgentCommunication.Desktop.Features.Login.ApiKeys;
using AgentCommunication.Desktop.Features.Login.QrCodes;
using AgentCommunication.Desktop.Features.Projects.Create;
using AgentCommunication.Desktop.Features.Projects.Details;
using AgentCommunication.Desktop.Features.Projects.Groups;
using AgentCommunication.Desktop.Features.Shared.Dialogs;
using AgentCommunication.Desktop.Features.Shared.Frames;
using AgentCommunication.Desktop.Features.Shared.Hosting;
using AgentCommunication.Desktop.Features.Shared.Languages;
using AgentCommunication.Desktop.Features.Shared.Themes;
using AgentCommunication.Desktop.Features.Shell;
using AgentCommunication.Desktop.Features.Shell.Instances;
using AgentCommunication.Desktop.Features.Tray;
using AgentCommunication.Desktop.Features.Updates;
using AgentCommunication.Desktop.Features.Workspace;
using AgentCommunication.Desktop.Features.Workspace.Navigation;
using AgentCommunication.Protocol.Channel;
using Microsoft.Extensions.DependencyInjection;

namespace AgentCommunication.Desktop;

internal static class Registrations
{
    /// <summary>Вікно; потребує в контейнері IWindowHost, IHostControl та ILanguagePreference.</summary>
    public static IServiceCollection AddDesktop(this IServiceCollection services)
    {
        services.AddLogging();
        services.AddSingleton(TimeProvider.System);

        return services.AddShell().AddShared().AddAppearance().AddLogin().AddWorkspace().AddUpdates();
    }

    private static IServiceCollection AddShell(this IServiceCollection services)
    {
        services.AddSingleton<ShellViewModel>();
        services.AddSingleton<UnavailableViewModel>();
        services.AddSingleton<IMainWindowPresenter, MainWindowPresenter>();
        services.AddSingleton<TrayViewModel>();
        services.AddSingleton<ITrayIcon, TrayIconPresenter>();
        services.AddSingleton(_ => BuildInstanceOptions());
        services.AddSingleton<IWindowInstance, WindowInstance>();

        return services;
    }

    private static IServiceCollection AddShared(this IServiceCollection services)
    {
        services.AddSingleton<IHostActionRunner, HostActionRunner>();
        services.AddSingleton<IHostMonitor, HostMonitor>();
        services.AddSingleton<ILanguageSwitcher, LanguageSwitcher>();
        services.AddSingleton<IMainWindowProvider, MainWindowProvider>();
        services.AddSingleton<IConfirmationDialog, ConfirmationDialog>();
        services.AddSingleton<IFolderPicker, FolderPicker>();
        services.AddSingleton<ILinkOpener, LinkOpener>();
        services.AddSingleton<IClipboardWriter, ClipboardWriter>();
        services.AddTransient<LanguagePickerViewModel>();

        return services;
    }

    private static IServiceCollection AddAppearance(this IServiceCollection services)
    {
        services.AddSingleton(_ => BuildThemeOptions());
        services.AddSingleton<IThemePreference, ThemePreference>();
        services.AddSingleton<IThemeSwitcher, ThemeSwitcher>();
        services.AddSingleton<ThemePickerViewModel>();
        services.AddSingleton<IWindowPlatform, WindowPlatform>();
        services.AddSingleton<IWindowFrame, WindowFrame>();
        services.AddSingleton<TitleBarViewModel>();

        return services;
    }

    private static IServiceCollection AddLogin(this IServiceCollection services)
    {
        services.AddSingleton<LoginViewModel>();
        services.AddSingleton<ILoginStepFactory, LoginStepFactory>();
        services.AddSingleton<ILoginEntrySelector, LoginEntrySelector>();
        services.AddSingleton<IApiKeyParser, ApiKeyParser>();
        services.AddSingleton<ILoginAnswerParser, LoginAnswerParser>();
        services.AddSingleton<IQrMatrixBuilder, QrMatrixBuilder>();
        services.AddTransient<ConnectingStepViewModel>();
        services.AddTransient<KeyStepViewModel>();
        services.AddTransient<QrStepViewModel>();
        services.AddTransient<FailedStepViewModel>();

        return services;
    }

    private static IServiceCollection AddWorkspace(this IServiceCollection services)
    {
        services.AddSingleton<WorkspaceViewModel>();
        services.AddSingleton<IWorkspacePageFactory, WorkspacePageFactory>();
        services.AddSingleton<IWorkspaceNavigator, WorkspaceNavigator>();
        services.AddSingleton<IProjectUsageBuilder, ProjectUsageBuilder>();
        services.AddSingleton<IGroupRowBuilder, GroupRowBuilder>();
        services.AddTransient<EmptyPageViewModel>();
        services.AddTransient<NewProjectViewModel>();
        services.AddTransient<GroupPickerViewModel>();
        services.AddTransient<AccountPageViewModel>();

        return services;
    }

    private static IServiceCollection AddUpdates(this IServiceCollection services)
    {
        services.AddSingleton<UpdateViewModel>();
        services.AddSingleton<UpdateCheckViewModel>();
        services.AddSingleton<IUpdateClient, VelopackUpdateClient>();
        services.AddSingleton<IHostVersionKeeper, HostVersionKeeper>();

        return services;
    }

    private static ThemePreferenceOptions BuildThemeOptions()
    {
        string? overridePath = Environment.GetEnvironmentVariable(DataFolder.OverrideVariable);
        return new() { DataFolder = DataFolder.Resolve(overridePath) };
    }

    private static WindowInstanceOptions BuildInstanceOptions()
    {
        string? dataFolder = Environment.GetEnvironmentVariable(DataFolder.OverrideVariable);
        return WindowInstanceOptionsBuilder.Build(dataFolder);
    }
}
