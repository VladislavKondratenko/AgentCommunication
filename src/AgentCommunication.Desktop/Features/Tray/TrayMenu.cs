using AgentCommunication.Desktop.Resources;
using Avalonia.Controls;
using Avalonia.Threading;

namespace AgentCommunication.Desktop.Features.Tray;

/// <summary>Меню значка; тексти й позначки завжди беруться з моделі.</summary>
internal sealed class TrayMenu
{
    private readonly TrayViewModel _viewModel;
    // Меню закривається одразу після вибору, тож причина невдалої паузи чекає людину в наступному його відкритті.
    private readonly NativeMenuItem _errorItem = new() { IsEnabled = false };
    private readonly NativeMenuItem _openItem = new();
    private readonly NativeMenuItem _pauseItem = new() { ToggleType = MenuItemToggleType.CheckBox };
    private readonly NativeMenuItem _exitItem = new();

    public TrayMenu(TrayViewModel viewModel)
    {
        _viewModel = viewModel;
        Menu = [_errorItem, _openItem, _pauseItem, new NativeMenuItemSeparator(), _exitItem];
        _openItem.Click += (_, _) => OpenRequested?.Invoke(this, EventArgs.Empty);
        _pauseItem.Click += (_, _) => TogglePause();
        _exitItem.Click += (_, _) => ExitRequested?.Invoke(this, EventArgs.Empty);
        viewModel.PropertyChanged += (_, _) => UpdateItems();
        UpdateItems();
    }

    public event EventHandler? OpenRequested;
    public event EventHandler? ExitRequested;

    public NativeMenu Menu { get; }

    private void TogglePause()
    {
        _viewModel.PauseForAll.Value = _viewModel.PauseForAll.Value is false;

        // У Windows меню після натискання ще й саме перемикає позначку: останнє слово — за моделлю.
        Dispatcher.UIThread.Post(UpdateItems);
    }

    private void UpdateItems()
    {
        _errorItem.Header = _viewModel.ErrorText;
        _errorItem.IsVisible = _viewModel.ErrorText is not null;
        _openItem.Header = Texts.TrayOpen;
        _pauseItem.Header = Texts.PauseForAll;
        _pauseItem.IsChecked = _viewModel.PauseForAll.Value;
        _pauseItem.IsEnabled = _viewModel.CanPauseForAll;
        _exitItem.Header = Texts.TrayExit;
    }
}
