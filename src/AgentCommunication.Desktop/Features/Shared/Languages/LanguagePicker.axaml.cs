using Avalonia.Controls;
using Avalonia.Interactivity;

namespace AgentCommunication.Desktop.Features.Shared.Languages;

internal sealed partial class LanguagePicker : UserControl
{
    public LanguagePicker() => InitializeComponent();

    protected override void OnLoaded(RoutedEventArgs args)
    {
        base.OnLoaded(args);
        if (DataContext is LanguagePickerViewModel { IsFocusExpected: true } picker)
        {
            picker.IsFocusExpected = false;
            OptionList.Focus();
        }
    }
}
