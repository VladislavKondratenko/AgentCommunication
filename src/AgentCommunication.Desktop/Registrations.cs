using AgentCommunication.Desktop.Features.Account;
using AgentCommunication.Desktop.Features.Login;
using AgentCommunication.Desktop.Features.Login.Answers;
using AgentCommunication.Desktop.Features.Login.ApiKeys;
using AgentCommunication.Desktop.Features.Login.QrCodes;
using AgentCommunication.Desktop.Features.Projects.Create;
using AgentCommunication.Desktop.Features.Projects.Details;
using AgentCommunication.Desktop.Features.Projects.Groups;
using AgentCommunication.Desktop.Features.Shared.Dialogs;
using AgentCommunication.Desktop.Features.Shared.Hosting;
using AgentCommunication.Desktop.Features.Shared.Languages;
using AgentCommunication.Desktop.Features.Shell;
using AgentCommunication.Desktop.Features.Workspace;
using AgentCommunication.Desktop.Features.Workspace.Navigation;
using Microsoft.Extensions.DependencyInjection;

namespace AgentCommunication.Desktop;

internal static class Registrations
{
    /// <summary>Вікно; потребує в контейнері IWindowHost та ILanguagePreference.</summary>
    public static IServiceCollection AddDesktop(this IServiceCollection services)
    {
        services.AddLogging();
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<ShellViewModel>();
        services.AddSingleton<UnavailableViewModel>();

        return services.AddShared().AddLogin().AddWorkspace();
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
}
