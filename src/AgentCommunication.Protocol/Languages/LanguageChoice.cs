namespace AgentCommunication.Protocol.Languages;

/// <summary>Вибір мови у вікні; System — українська, якщо вона в системі, інакше англійська (X27).</summary>
public enum LanguageChoice
{
    None = 0,
    System = 1,
    Ukrainian = 2,
    English = 3,
}
