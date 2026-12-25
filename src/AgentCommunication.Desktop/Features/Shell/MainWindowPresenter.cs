using AgentCommunication.Desktop.Features.Shared.Hosting;
using AgentCommunication.Desktop.Features.Tray;
using Avalonia.Controls;

namespace AgentCommunication.Desktop.Features.Shell;

internal sealed class MainWindowPresenter : IMainWindowPresenter
{
    private readonly ShellViewModel _shell;
    private readonly IHostMonitor _monitor;
    private readonly ITrayIcon _trayIcon;
    private readonly AsyncCommand _refreshCommand;

    private Window? _window;

    public MainWindowPresenter(ShellViewModel shell, IHostMonitor monitor, ITrayIcon trayIcon)
    {
        _shell = shell;
        _monitor = monitor;
        _trayIcon = trayIcon;
        _refreshCommand = new(monitor.FetchAsync);
    }

    public void Track(Window window)
    {
        _window = window;
        window.Closing += (_, args) => ReplaceClosing(window, args);
    }

    public void Open()
    {
        if (_window is null)
        {
            return;
        }

        if (_window.IsVisible is false)
        {
            _shell.Resume();
            _monitor.Pace = PollPace.Window;
            _refreshCommand.Execute(null);
            _window.Show();
        }

        if (_window.WindowState == WindowState.Minimized)
        {
            _window.WindowState = WindowState.Normal;
        }

        _window.Activate();
    }

    // Лише закриття самого вікна: вихід із програми, Cmd+Q і завершення системи мають інші причини, їх не затримуємо.
    private void ReplaceClosing(Window window, WindowClosingEventArgs args)
    {
        if (args.CloseReason != WindowCloseReason.WindowClosing || _trayIcon.IsAvailable is false)
        {
            return;
        }

        args.Cancel = true;
        foreach (Window dialog in window.OwnedWindows)
        {
            dialog.Close();
        }

        _shell.Unload();
        _monitor.Pace = PollPace.Tray;
        window.Hide();
    }
}
