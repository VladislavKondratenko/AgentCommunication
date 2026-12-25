namespace AgentCommunication.Desktop.Features.Shared.Themes;

/// <summary>Збережений вибір теми вікна.</summary>
internal interface IThemePreference
{
    public ThemeChoice Choice { get; }
    public ValueTask UpdateAsync(ThemeChoice choice, CancellationToken cancellationToken);
}
