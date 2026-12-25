using Avalonia.Controls;
using Avalonia.Interactivity;

namespace AgentCommunication.Desktop.Features.Login.ApiKeys;

internal sealed partial class KeyStepView : UserControl
{
    public KeyStepView() => InitializeComponent();

    protected override void OnLoaded(RoutedEventArgs args)
    {
        base.OnLoaded(args);
        if (DataContext is KeyStepViewModel { LanguagePicker.IsFocusExpected: false })
        {
            ApiIdBox.Focus();
        }
    }
}
