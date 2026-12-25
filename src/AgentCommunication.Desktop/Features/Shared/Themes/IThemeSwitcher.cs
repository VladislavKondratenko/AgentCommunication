namespace AgentCommunication.Desktop.Features.Shared.Themes;

/// <summary>Тема всіх вікон програми: ставить її на старті й міняє без перезапуску.</summary>
internal interface IThemeSwitcher
{
    public ThemeChoice Choice { get; }
    public void Activate();
    public ValueTask SelectAsync(ThemeChoice choice, CancellationToken cancellationToken);
}
