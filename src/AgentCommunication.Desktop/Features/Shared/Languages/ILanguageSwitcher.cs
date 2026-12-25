using AgentCommunication.Protocol.Languages;

namespace AgentCommunication.Desktop.Features.Shared.Languages;

/// <summary>Мова вікна: ставить її на старті й міняє без перезапуску (X27).</summary>
internal interface ILanguageSwitcher
{
    public event EventHandler? Changed;
    public LanguageChoice Choice { get; }
    public void Activate();
    public ValueTask SelectAsync(LanguageChoice choice, CancellationToken cancellationToken);
}
