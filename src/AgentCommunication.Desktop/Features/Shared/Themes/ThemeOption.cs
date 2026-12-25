using AgentCommunication.Desktop.Resources;

namespace AgentCommunication.Desktop.Features.Shared.Themes;

/// <summary>Рядок вибору теми.</summary>
internal sealed record class ThemeOption
{
    public required ThemeChoice Choice { get; init; }
    public string Title => Choice switch
    {
        ThemeChoice.Light => Texts.ThemeLight,
        ThemeChoice.Dark => Texts.ThemeDark,
        _ => Texts.ThemeSystem,
    };
}
