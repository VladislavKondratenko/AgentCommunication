using Avalonia;
using Avalonia.Controls.Primitives;
using Avalonia.Media;

namespace AgentCommunication.Desktop.Controls;

/// <summary>Контурна іконка в сітці 24×24; колір — від тексту довкола.</summary>
internal sealed class LineIcon : TemplatedControl
{
    public static readonly StyledProperty<Geometry?> DataProperty =
        AvaloniaProperty.Register<LineIcon, Geometry?>(nameof(Data));

    public Geometry? Data
    {
        get => GetValue(DataProperty);
        set => SetValue(DataProperty, value);
    }
}
