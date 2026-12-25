using Avalonia.Controls;
using Avalonia.Interactivity;

namespace AgentCommunication.Desktop.Features.Shared.Dialogs;

internal sealed partial class ConfirmationWindow : Window
{
    public ConfirmationWindow()
    {
        InitializeComponent();
        CancelButton.Click += (_, _) => Close(false);
        ConfirmButton.Click += (_, _) => Close(true);
    }

    protected override void OnLoaded(RoutedEventArgs args)
    {
        base.OnLoaded(args);

        // Безпечний вибір отримує фокус першим: Enter не має нічого видаляти.
        CancelButton.Focus();
    }
}
