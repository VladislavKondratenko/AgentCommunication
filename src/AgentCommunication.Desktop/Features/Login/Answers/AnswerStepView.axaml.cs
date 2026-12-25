using Avalonia.Controls;
using Avalonia.Interactivity;

namespace AgentCommunication.Desktop.Features.Login.Answers;

internal sealed partial class AnswerStepView : UserControl
{
    public AnswerStepView() => InitializeComponent();

    protected override void OnLoaded(RoutedEventArgs args)
    {
        base.OnLoaded(args);
        AnswerBox.Focus();
    }
}
