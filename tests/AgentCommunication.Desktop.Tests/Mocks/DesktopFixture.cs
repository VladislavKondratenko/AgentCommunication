using AgentCommunication.Desktop.Features.Login;
using AgentCommunication.Desktop.Features.Shared.Dialogs;
using AgentCommunication.Desktop.Features.Shared.Frames;
using AgentCommunication.Desktop.Features.Shared.Hosting;
using AgentCommunication.Desktop.Features.Shared.Languages;
using AgentCommunication.Desktop.Features.Shared.Themes;
using AgentCommunication.Desktop.Features.Shell;
using AgentCommunication.Desktop.Features.Tray;
using AgentCommunication.Desktop.Features.Updates;
using AgentCommunication.Desktop.Features.Workspace;
using AgentCommunication.Desktop.Features.Workspace.Navigation;
using AgentCommunication.Domain.Connection;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Domain.Projects;
using AgentCommunication.Protocol.Languages;
using AgentCommunication.Protocol.Updates;
using AgentCommunication.Protocol.Window;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;

namespace AgentCommunication.Desktop.Tests.Mocks;

/// <summary>Усе вікно, крім фонового процесу, системних діалогів і годинника: вони підставні (T5).</summary>
internal sealed class DesktopFixture : IDisposable
{
    private readonly ServiceProvider _provider;

    public DesktopFixture()
    {
        ServiceCollection services = new();
        services.AddDesktop();
        services.AddSingleton(Host);
        services.AddSingleton(HostControl);
        services.AddSingleton(UpdateClient);
        services.AddSingleton(UpdateMark);
        services.AddSingleton(VersionNews);
        services.AddSingleton<ILanguagePreference>(Language);
        services.AddSingleton<IThemePreference>(Theme);
        services.AddSingleton(Platform);
        services.AddSingleton<TimeProvider>(Time);
        services.AddSingleton(FolderPicker);
        services.AddSingleton(ConfirmationDialog);
        services.AddSingleton(LinkOpener);
        services.AddSingleton(Clipboard);
        services.AddSingleton(TrayIcon);
        _provider = services.BuildServiceProvider();

        TrayIcon.IsAvailable.Returns(true);
        SetStatus(Samples.BuildStatus(ConnectionState.Connected));
        SetProjects([.. Samples.Projects]);
        Host.GetGroupsAsync(Arg.Any<CancellationToken>()).Returns(Samples.Groups);
        Host.GetRepositoryAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(Samples.Repository);
        FolderPicker.PickAsync(Arg.Any<CancellationToken>()).Returns(Samples.Repository.Folder);
        LinkOpener.OpenAsync(Arg.Any<Uri>(), Arg.Any<CancellationToken>()).Returns(true);
        _provider.GetRequiredService<ILanguageSwitcher>().Activate();
    }

    public IWindowHost Host { get; } = Substitute.For<IWindowHost>();
    public IHostControl HostControl { get; } = Substitute.For<IHostControl>();
    public IUpdateClient UpdateClient { get; } = Substitute.For<IUpdateClient>();
    public IUpdateMark UpdateMark { get; } = Substitute.For<IUpdateMark>();
    public IVersionNews VersionNews { get; } = Substitute.For<IVersionNews>();
    public FakeLanguagePreference Language { get; } = new();
    public FakeThemePreference Theme { get; } = new();
    public IWindowPlatform Platform { get; } = Substitute.For<IWindowPlatform>();
    public FakeTimeProvider Time { get; } = new();
    public IFolderPicker FolderPicker { get; } = Substitute.For<IFolderPicker>();
    public IConfirmationDialog ConfirmationDialog { get; } = Substitute.For<IConfirmationDialog>();
    public ILinkOpener LinkOpener { get; } = Substitute.For<ILinkOpener>();
    public IClipboardWriter Clipboard { get; } = Substitute.For<IClipboardWriter>();
    public ITrayIcon TrayIcon { get; } = Substitute.For<ITrayIcon>();
    public TrayViewModel Tray => _provider.GetRequiredService<TrayViewModel>();
    public IMainWindowPresenter Presenter => _provider.GetRequiredService<IMainWindowPresenter>();
    public ShellViewModel Shell => _provider.GetRequiredService<ShellViewModel>();
    public UpdateViewModel Update => _provider.GetRequiredService<UpdateViewModel>();
    public IHostVersionKeeper VersionKeeper => _provider.GetRequiredService<IHostVersionKeeper>();
    public LoginViewModel Login => _provider.GetRequiredService<LoginViewModel>();
    public WorkspaceViewModel Workspace => _provider.GetRequiredService<WorkspaceViewModel>();
    public IWorkspaceNavigator Navigator => _provider.GetRequiredService<IWorkspaceNavigator>();
    public ILanguageSwitcher Languages => _provider.GetRequiredService<ILanguageSwitcher>();
    public IThemeSwitcher Themes => _provider.GetRequiredService<IThemeSwitcher>();
    public IWindowFrame Frame => _provider.GetRequiredService<IWindowFrame>();
    public IHostMonitor Monitor => _provider.GetRequiredService<IHostMonitor>();

    // Так само, як App: заголовок вікна залежить від підставної системи.
    public MainWindow BuildWindow()
    {
        MainWindow window = new() { DataContext = Shell };
        Frame.Apply(window, window.TopBar);
        return window;
    }

    public void SetStatus(ConnectionStatus status)
    {
        Host.GetConnectionAsync(Arg.Any<CancellationToken>()).Returns(status);
    }

    public void SetProjects(params ProjectSummary[] projects)
    {
        Host.GetProjectsAsync(Arg.Any<CancellationToken>()).Returns(projects);
    }

    public void SetHostUnavailable(string errorText)
    {
        DomainException exception = new(ErrorCode.HostUnavailable, errorText);
        Host.GetConnectionAsync(Arg.Any<CancellationToken>()).Returns(ValueTask.FromException<ConnectionStatus>(exception));
    }

    public async ValueTask OpenAsync(ConnectionState state)
    {
        _ = Shell;
        SetStatus(Samples.BuildStatus(state));
        await Monitor.FetchAsync(CancellationToken.None);
    }

    public TPage GetPage<TPage>()
        where TPage : class
    {
        return Workspace.Page as TPage ?? throw new InvalidOperationException("Відкрито іншу сторінку.");
    }

    public TStep GetStep<TStep>()
        where TStep : class
    {
        return Login.Step as TStep ?? throw new InvalidOperationException("Відкрито інший крок.");
    }

    public void Dispose() => _provider.Dispose();
}
