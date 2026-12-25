using System.Globalization;

namespace AgentCommunication.Protocol.Languages;

/// <summary>Мова текстів для людини: спільна для вікна, команд і фонового процесу (X27).</summary>
public interface ILanguagePreference
{
    public LanguageChoice Choice { get; }
    public CultureInfo Culture { get; }
    public ValueTask UpdateAsync(LanguageChoice choice, CancellationToken cancellationToken);
}
