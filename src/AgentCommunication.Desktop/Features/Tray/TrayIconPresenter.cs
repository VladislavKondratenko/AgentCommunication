using Avalonia;
using Avalonia.Controls;
using Avalonia.Platform;

namespace AgentCommunication.Desktop.Features.Tray;

internal sealed class TrayIconPresenter : ITrayIcon
{
    // У .ico є окремі малі розміри для панелі завдань Windows; macOS зменшує сама, і їй простіше один великий .png.
    private static readonly Uri WindowsImage = new("avares://AgentCommunication.Desktop/Assets/icon.ico");
    private static readonly Uri MacImage = new("avares://AgentCommunication.Desktop/Assets/icon.png");

    private readonly TrayViewModel _viewModel;

    private TrayIcon? _icon;

    public TrayIconPresenter(TrayViewModel viewModel)
    {
        _viewModel = viewModel;
    }

    public event EventHandler? OpenRequested;
    public event EventHandler? ExitRequested;

    // Avalonia не каже прямо, чи створила значок: меню системи з'являється лише разом із ним.
    public bool IsAvailable => _icon?.NativeMenuExporter is not null;

    public void Start()
    {
        if (_icon is not null || Application.Current is not { } application)
        {
            return;
        }

        TrayMenu menu = new(_viewModel);
        menu.OpenRequested += (_, _) => RequestOpen();
        menu.ExitRequested += (_, _) => ExitRequested?.Invoke(this, EventArgs.Empty);

        _icon = new() { Icon = LoadImage(), Menu = menu.Menu, ToolTipText = _viewModel.ToolTipText };
        _icon.Clicked += (_, _) => RequestOpen();
        _viewModel.PropertyChanged += (_, _) => _icon.ToolTipText = _viewModel.ToolTipText;
        TrayIcon.SetIcons(application, [_icon]);
    }

    private static WindowIcon LoadImage()
    {
        Uri address = OperatingSystem.IsWindows() ? WindowsImage : MacImage;
        using Stream stream = AssetLoader.Open(address);
        return new(stream);
    }

    private void RequestOpen()
    {
        _viewModel.ClearError();
        OpenRequested?.Invoke(this, EventArgs.Empty);
    }
}
