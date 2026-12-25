using System.Text.Json.Nodes;

namespace AgentCommunication.Host.Features.Projects.Hooks;

/// <summary>Особисті налаштування Claude Code в корені репозиторію; за символьними посиланнями не ходить.</summary>
internal interface IHookSettingsFile
{
    public bool IsLinked(string root);

    /// <summary>Null — файлу немає; пошкоджений файл — DomainException.</summary>
    public ValueTask<JsonObject?> LoadAsync(string root, CancellationToken cancellationToken);

    /// <summary>
    /// Читає файл, застосовує зміну й замінює його. Якщо тим часом файл змінила інша програма, зміна застосовується до
    /// нового вмісту, тож change має бути придатна до повтору. Без змін файл не чіпається.
    /// </summary>
    public ValueTask UpdateAsync(string root, Action<JsonObject> change, CancellationToken cancellationToken);
}
