namespace AgentCommunication.Protocol.Languages;

/// <summary>Вміст файлу з вибором мови.</summary>
internal sealed record class LanguageSettings
{
    public required LanguageChoice Choice { get; init; }
}
