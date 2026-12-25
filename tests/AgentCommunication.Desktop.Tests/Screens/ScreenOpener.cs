using AgentCommunication.Desktop.Features.Login.ApiKeys;
using AgentCommunication.Desktop.Features.Login.QrCodes;
using AgentCommunication.Desktop.Features.Projects.Create;
using AgentCommunication.Desktop.Features.Shared.Dialogs;
using AgentCommunication.Desktop.Tests.Mocks;
using AgentCommunication.Domain.Connection;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Domain.Projects;
using NSubstitute;

namespace AgentCommunication.Desktop.Tests.Screens;

/// <summary>Доводить вікно до потрібного екрана тими самими діями, що й людина.</summary>
internal static class ScreenOpener
{
    private const string UnavailableText = "Не вдалося запустити фоновий процес.";
    private const string PasswordErrorText = "Пароль не підійшов. Спробуйте ще раз.";
    private const string ConversionErrorText =
        "Telegram не відповів, тож невідомо, чи група стала супергрупою. Оновіть список, перш ніж пробувати ще раз.";
    private const string NewVersion = "0.2.0-beta.1";
    private const string FailedText = "Telegram не відповідає. Перевірте інтернет.";

    public static async ValueTask OpenAsync(DesktopFixture desktop, ScreenKind screen)
    {
        if (screen == ScreenKind.Unavailable)
        {
            _ = desktop.Shell;
            desktop.SetHostUnavailable(UnavailableText);
            await desktop.Monitor.FetchAsync(CancellationToken.None);
            return;
        }

        if (screen == ScreenKind.Empty)
        {
            desktop.SetProjects();
        }

        await desktop.OpenAsync(FindState(screen));
        await PrepareAsync(desktop, screen);
    }

    private static ConnectionState FindState(ScreenKind screen)
    {
        return screen switch
        {
            ScreenKind.Connecting => ConnectionState.Connecting,
            ScreenKind.Key or ScreenKind.KeyHelp => ConnectionState.NoKey,
            ScreenKind.QrCode or ScreenKind.KeyReplacement => ConnectionState.WaitingForQrScan,
            ScreenKind.Phone => ConnectionState.WaitingForPhone,
            ScreenKind.Code => ConnectionState.WaitingForCode,
            ScreenKind.Password or ScreenKind.PasswordError => ConnectionState.WaitingForPassword,
            ScreenKind.Failed => ConnectionState.Failed,
            _ => ConnectionState.Connected,
        };
    }

    private static async ValueTask PrepareAsync(DesktopFixture desktop, ScreenKind screen)
    {
        ValueTask preparation = screen switch
        {
            ScreenKind.KeyHelp => desktop.GetStep<KeyStepViewModel>().OpenKeyPageCommand.ExecuteAsync(CancellationToken.None),
            ScreenKind.KeyReplacement => OpenPageAsync(() => desktop.GetStep<QrStepViewModel>().ReturnCommand.Execute(null)),
            ScreenKind.PasswordError => ReportErrorAsync(desktop, ConnectionState.WaitingForPassword, PasswordErrorText),
            ScreenKind.Failed => ReportErrorAsync(desktop, ConnectionState.Failed, FailedText),
            ScreenKind.NewProject => OpenPageAsync(desktop.Navigator.OpenNewProject),
            ScreenKind.NewProjectGroups => PickFolderAsync(desktop),
            ScreenKind.NewProjectBasicGroup => SelectBasicGroupAsync(desktop),
            ScreenKind.GroupConversionError => FailConversionAsync(desktop),
            ScreenKind.ProjectNearLimit => OpenPageAsync(() => desktop.Navigator.OpenProject(Samples.Journal)),
            ScreenKind.ProjectPaused => OpenPageAsync(() => desktop.Navigator.OpenProject(Samples.Research)),
            ScreenKind.ProjectOrchestrator => SetOrchestratorAsync(desktop, OrchestratorState.Reachable),
            ScreenKind.ProjectOrchestratorClosed => SetOrchestratorAsync(desktop, OrchestratorState.Unreachable),
            ScreenKind.GroupChange => OpenPageAsync(() => desktop.Navigator.OpenGroupChange(Samples.Bookstore)),
            ScreenKind.UpdateAvailable => FindUpdateAsync(desktop),
            ScreenKind.UpdateFailed => FailUpdateAsync(desktop),
            ScreenKind.Account => OpenPageAsync(desktop.Navigator.OpenAccount),
            _ => ValueTask.CompletedTask,
        };
        await preparation;
    }

    private static ValueTask OpenPageAsync(Action open)
    {
        open();
        return ValueTask.CompletedTask;
    }

    private static async ValueTask ReportErrorAsync(DesktopFixture desktop, ConnectionState state, string errorText)
    {
        ConnectionStatus status = new() { State = state, ErrorText = errorText };
        desktop.SetStatus(status);
        await desktop.Monitor.FetchAsync(CancellationToken.None);
    }

    private static async ValueTask SetOrchestratorAsync(DesktopFixture desktop, OrchestratorState state)
    {
        ProjectSummary project = Samples.Projects[0] with { Orchestrator = state };
        desktop.SetProjects(project);
        await desktop.Monitor.FetchAsync(CancellationToken.None);
    }

    private static async ValueTask PickFolderAsync(DesktopFixture desktop)
    {
        desktop.Navigator.OpenNewProject();
        NewProjectViewModel page = desktop.GetPage<NewProjectViewModel>();
        await page.PickFolderCommand.ExecuteAsync(CancellationToken.None);
    }

    private static async ValueTask SelectBasicGroupAsync(DesktopFixture desktop)
    {
        await PickFolderAsync(desktop);
        NewProjectViewModel page = desktop.GetPage<NewProjectViewModel>();
        page.Picker.SelectedRow = page.Picker.Rows.Single(row => row.Group.Id == Samples.BasicGroupId);
    }

    private static async ValueTask FindUpdateAsync(DesktopFixture desktop)
    {
        using CancellationTokenSource closing = new();
        desktop.UpdateClient.FindNewVersionAsync(Arg.Any<CancellationToken>()).Returns(NewVersion);
        Task watching = desktop.Update.WatchAsync(closing.Token).AsTask();
        await closing.CancelAsync();
        await watching;
    }

    private static async ValueTask FailUpdateAsync(DesktopFixture desktop)
    {
        HttpRequestException failure = new();
        desktop.UpdateClient
            .LoadUpdateAsync(Arg.Any<IProgress<int>>(), Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromException(failure));
        await FindUpdateAsync(desktop);
        await desktop.Update.UpdateCommand.ExecuteAsync(CancellationToken.None);
    }

    private static async ValueTask FailConversionAsync(DesktopFixture desktop)
    {
        DomainException failure = new(ErrorCode.DeliveryUnknown, ConversionErrorText);
        desktop.ConfirmationDialog.ConfirmAsync(Arg.Any<ConfirmationRequest>(), Arg.Any<CancellationToken>()).Returns(true);
        desktop.Host.ConvertGroupAsync(Samples.BasicGroupId, Arg.Any<CancellationToken>())
            .Returns(ValueTask.FromException<GroupSummary>(failure));

        await SelectBasicGroupAsync(desktop);
        NewProjectViewModel page = desktop.GetPage<NewProjectViewModel>();
        await page.Picker.Conversion.ConvertCommand.ExecuteAsync(CancellationToken.None);
    }
}
