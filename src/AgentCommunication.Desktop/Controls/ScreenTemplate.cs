using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Markup.Xaml.Templates;
using Avalonia.Metadata;

namespace AgentCommunication.Desktop.Controls;

/// <summary>
/// Екран для моделі. Стандартний DataTemplate повторно використовує вже збудований екран, а нам потрібен новий:
/// тоді він читає тексти чинною мовою (X27) і ставить фокус у перше поле кожного кроку.
/// </summary>
internal sealed class ScreenTemplate : IDataTemplate
{
    [DataType]
    public Type? DataType { get; set; }

    [Content]
    [TemplateContent]
    public object? Content { get; set; }

    public bool Match(object? data) => DataType?.IsInstanceOfType(data) is true;

    public Control? Build(object? param) => TemplateContent.Load(Content)?.Result;
}
