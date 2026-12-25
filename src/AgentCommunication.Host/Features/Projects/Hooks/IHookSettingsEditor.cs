using System.Text.Json.Nodes;

namespace AgentCommunication.Host.Features.Projects.Hooks;

/// <summary>Записи утиліти серед хуків у налаштуваннях Claude Code; чужих не чіпає.</summary>
internal interface IHookSettingsEditor
{
    /// <summary>Чи стоять усі хуки з каталогу й чи ведуть вони на поточну програму.</summary>
    public bool HasCurrentHooks(JsonObject settings);

    /// <summary>
    /// Чи збігаються записи утиліти з каталогом цілком: жодного зайвого, ті самі події, умови й час очікування.
    /// </summary>
    public bool HasLatestHooks(JsonObject settings);

    /// <summary>Чи є бодай один запис утиліти, зокрема застарілий.</summary>
    public bool HasOwnHooks(JsonObject settings);

    /// <summary>Програми, на які ведуть записи утиліти.</summary>
    public IReadOnlyList<string> ListPrograms(JsonObject settings);
    public void AddHooks(JsonObject settings);
    public void RemoveHooks(JsonObject settings);
}
