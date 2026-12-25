using AgentCommunication.Desktop.Features.Shared.Frames;
using AgentCommunication.Desktop.Features.Shared.Hosting;
using AgentCommunication.Desktop.Features.Shared.Themes;
using AgentCommunication.Desktop.Features.Shell;
using AgentCommunication.Desktop.Features.Shell.Instances;
using AgentCommunication.Desktop.Features.Tray;
using AgentCommunication.Desktop.Features.Updates;
using AgentCommunication.Protocol.Versions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using Microsoft.Extensions.DependencyInjection;

namespace AgentCommunication.Desktop;

internal sealed partial class App : Application
{
    private readonly IServiceProvider _services;
    private readonly CancellationTokenSource _closing = new();

    public App(IServiceProvider services)
    {
        _services = services;
    }

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // Не за останнім вікном: меню значка у Windows — теж вікно.
            desktop.ShutdownMode = ShutdownMode.OnMainWindowClose;
            desktop.MainWindow = BuildMainWindow();
            desktop.Startup += (_, _) => StartWatching();
            desktop.Exit += (_, _) => _closing.Cancel();
            BindTray(desktop, desktop.MainWindow);
        }

        base.OnFrameworkInitializationCompleted();
    }

    private MainWindow BuildMainWindow()
    {
        // До появи вікна: інакше воно блимнуло б темою системи.
        _services.GetRequiredService<IThemeSwitcher>().Activate();

        MainWindow window = new() { DataContext = _services.GetRequiredService<ShellViewModel>() };
        _services.GetRequiredService<IWindowFrame>().Apply(window, window.TopBar);
        return window;
    }

    private void BindTray(IClassicDesktopStyleApplicationLifetime desktop, Window window)
    {
        IMainWindowPresenter presenter = _services.GetRequiredService<IMainWindowPresenter>();
        presenter.Track(window);

        ITrayIcon trayIcon = _services.GetRequiredService<ITrayIcon>();
        trayIcon.OpenRequested += (_, _) => presenter.Open();
        // Окремою дією диспетчера: меню, з якого прийшла команда, має спершу закритися.
        trayIcon.ExitRequested += (_, _) => Dispatcher.UIThread.Post(() => desktop.TryShutdown());
        trayIcon.Start();

        IWindowInstance instance = _services.GetRequiredService<IWindowInstance>();
        instance.OpenRequested += (_, _) => presenter.Open();

        // macOS: клік по значку в Dock, коли вікно сховане.
        if (TryGetFeature(typeof(IActivatableLifetime)) is IActivatableLifetime activation)
        {
            activation.Activated += (_, args) => OpenOnReopen(presenter, args);
        }
    }

    private static void OpenOnReopen(IMainWindowPresenter presenter, ActivatedEventArgs args)
    {
        if (args.Kind == ActivationKind.Reopen)
        {
            presenter.Open();
        }
    }

    // async void: неочікуваний виняток має дійти до диспетчера, а не загубитися в Task.
    private async void StartWatching()
    {
        IHostMonitor monitor = _services.GetRequiredService<IHostMonitor>();
        IWindowInstance instance = _services.GetRequiredService<IWindowInstance>();
        Task watchingInstances = instance.WatchAsync(_closing.Token).AsTask();
        IHostVersionKeeper versionKeeper = _services.GetRequiredService<IHostVersionKeeper>();
        await versionKeeper.StopOutdatedAsync(ProgramVersion.Current, _closing.Token);

        UpdateViewModel update = _services.GetRequiredService<UpdateViewModel>();
        Task watchingHost = monitor.WatchAsync(_closing.Token).AsTask();
        Task watchingUpdates = update.WatchAsync(_closing.Token).AsTask();
        await Task.WhenAll(watchingInstances, watchingHost, watchingUpdates);
    }
}
