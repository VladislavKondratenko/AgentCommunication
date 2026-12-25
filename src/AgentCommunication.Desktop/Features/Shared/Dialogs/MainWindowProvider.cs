using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;

namespace AgentCommunication.Desktop.Features.Shared.Dialogs;

internal sealed class MainWindowProvider : IMainWindowProvider
{
    private const string NoWindowText = "Головне вікно ще не відкрито.";

    public Window GetMainWindow()
    {
        IApplicationLifetime? lifetime = Application.Current?.ApplicationLifetime;
        return lifetime is IClassicDesktopStyleApplicationLifetime { MainWindow: { } window }
            ? window
            : throw new InvalidOperationException(NoWindowText);
    }
}
