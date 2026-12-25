using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;

namespace AgentCommunication.Desktop.Controls;

/// <summary>
/// Число з кнопками «менше» і «більше». Введене з клавіатури діє після Enter або виходу з поля: проміжні цифри
/// («5» на шляху до «50») не мають зберігатися.
/// </summary>
[TemplatePart(TextPartName, typeof(TextBox))]
[TemplatePart(LessPartName, typeof(Button))]
[TemplatePart(MorePartName, typeof(Button))]
internal sealed class NumberStepper : TemplatedControl
{
    public static readonly StyledProperty<int> ValueProperty =
        AvaloniaProperty.Register<NumberStepper, int>(nameof(Value), defaultBindingMode: BindingMode.TwoWay);
    public static readonly StyledProperty<int> MinimumProperty =
        AvaloniaProperty.Register<NumberStepper, int>(nameof(Minimum));
    public static readonly StyledProperty<int> MaximumProperty =
        AvaloniaProperty.Register<NumberStepper, int>(nameof(Maximum), int.MaxValue);
    public static readonly StyledProperty<int> StepProperty =
        AvaloniaProperty.Register<NumberStepper, int>(nameof(Step));

    private const string TextPartName = "PART_Text";
    private const string LessPartName = "PART_Less";
    private const string MorePartName = "PART_More";

    private TextBox? _textBox;

    public int Value
    {
        get => GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public int Minimum
    {
        get => GetValue(MinimumProperty);
        set => SetValue(MinimumProperty, value);
    }

    public int Maximum
    {
        get => GetValue(MaximumProperty);
        set => SetValue(MaximumProperty, value);
    }

    public int Step
    {
        get => GetValue(StepProperty);
        set => SetValue(StepProperty, value);
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs args)
    {
        base.OnApplyTemplate(args);

        _textBox = args.NameScope.Get<TextBox>(TextPartName);
        Button lessButton = args.NameScope.Get<Button>(LessPartName);
        Button moreButton = args.NameScope.Get<Button>(MorePartName);

        _textBox.LostFocus += (_, _) => CommitText();
        _textBox.KeyDown += (_, keyArgs) => CommitOnEnter(keyArgs);
        lessButton.Click += (_, _) => UpdateValue(Value - Step);
        moreButton.Click += (_, _) => UpdateValue(Value + Step);
        WriteText();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ValueProperty)
        {
            WriteText();
        }
    }

    private void CommitOnEnter(KeyEventArgs args)
    {
        if (args.Key == Key.Enter)
        {
            CommitText();
            args.Handled = true;
        }
    }

    // Не число — повертаємо попереднє значення, а не вгадуємо.
    private void CommitText()
    {
        bool isNumber = int.TryParse(_textBox?.Text, NumberStyles.None, CultureInfo.InvariantCulture, out int typedValue);
        int newValue = isNumber ? typedValue : Value;
        UpdateValue(newValue);
    }

    private void UpdateValue(int value)
    {
        int allowedValue = Math.Clamp(value, Minimum, Maximum);
        SetCurrentValue(ValueProperty, allowedValue);
        WriteText();
    }

    private void WriteText()
    {
        if (_textBox is not null)
        {
            _textBox.Text = Value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
