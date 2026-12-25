using AgentCommunication.Desktop.Controls;
using AgentCommunication.Desktop.Tests.Mocks;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using Xunit;

namespace AgentCommunication.Desktop.Tests.Controls;

public sealed class NumberStepperTests
{
    private const int Initial = 50;

    [Theory(DisplayName = "Введене діє після Enter; мінімум дотримано, не число відкидається")]
    [InlineData("80", 80)]
    [InlineData("1", 5)]
    [InlineData("abc", Initial)]
    public async Task Type_CommitsOnEnter(string text, int expected)
    {
        await HeadlessApp.RunAsync(() =>
        {
            NumberStepper stepper = new() { Value = Initial, Minimum = 5, Maximum = 9999, Step = 5 };
            Window window = new() { Content = stepper };
            window.Show();
            TextBox textBox = stepper.GetVisualDescendants().OfType<TextBox>().Single();

            textBox.Focus();
            textBox.SelectAll();
            window.KeyTextInput(text);
            int beforeEnter = stepper.Value;
            window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);

            Assert.Equal(Initial, beforeEnter);
            Assert.Equal(expected, stepper.Value);
            window.Close();
            return Task.CompletedTask;
        });
    }
}
