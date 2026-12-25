using Avalonia;
using Avalonia.Controls;

namespace AgentCommunication.Desktop.Features.Shared.Frames;

/// <summary>Прозора смуга вгорі вікна: за неї вікно тягнуть, а у Windows на ній ще й кнопки вікна.</summary>
internal sealed partial class TitleBar : UserControl
{
    // Висота рідного заголовка Windows 11; рідні кнопки macOS теж уміщаються.
    public const double StripHeight = 32;

    private Window? _window;

    public TitleBar()
    {
        InitializeComponent();
        MinimizeButton.Click += (_, _) => SetWindowState(WindowState.Minimized);
        MaximizeButton.Click += (_, _) => SetWindowState(WindowState.Maximized);
        RestoreButton.Click += (_, _) => SetWindowState(WindowState.Normal);
        CloseButton.Click += (_, _) => _window?.Close();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs args)
    {
        base.OnAttachedToVisualTree(args);
        if (TopLevel.GetTopLevel(this) is Window window)
        {
            _window = window;
            window.PropertyChanged += UpdateOnStateChange;
            UpdateButtons(window);
        }
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs args)
    {
        base.OnDetachedFromVisualTree(args);
        if (_window is not null)
        {
            _window.PropertyChanged -= UpdateOnStateChange;
            _window = null;
        }
    }

    private void UpdateOnStateChange(object? sender, AvaloniaPropertyChangedEventArgs args)
    {
        if (_window is not null && args.Property == Window.WindowStateProperty)
        {
            UpdateButtons(_window);
        }
    }

    private void UpdateButtons(Window window)
    {
        bool isMaximized = window.WindowState == WindowState.Maximized;
        MinimizeButton.IsVisible = window.CanMinimize;
        MaximizeButton.IsVisible = window.CanMaximize && isMaximized is false;
        RestoreButton.IsVisible = window.CanMaximize && isMaximized;
    }

    private void SetWindowState(WindowState state)
    {
        if (_window is not null)
        {
            _window.WindowState = state;
        }
    }
}
