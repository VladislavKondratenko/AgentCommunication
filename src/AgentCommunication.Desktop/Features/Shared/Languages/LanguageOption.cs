using AgentCommunication.Desktop.Resources;
using AgentCommunication.Protocol.Languages;

namespace AgentCommunication.Desktop.Features.Shared.Languages;

/// <summary>Рядок вибору мови; назву мови пишемо нею самою, щоб її впізнав той, хто інших не читає.</summary>
internal sealed record class LanguageOption
{
    private const string UkrainianTitle = "Українська";
    private const string EnglishTitle = "English";

    public required LanguageChoice Choice { get; init; }
    public string Title => Choice switch
    {
        LanguageChoice.Ukrainian => UkrainianTitle,
        LanguageChoice.English => EnglishTitle,
        _ => Texts.LanguageSystem,
    };
}
